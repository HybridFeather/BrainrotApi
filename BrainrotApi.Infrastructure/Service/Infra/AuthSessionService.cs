using System.Security.Cryptography;
using System.Text;
using BrainrotApi.Core.Constant;
using BrainrotApi.Core.Data.Entity.Infra;
using BrainrotApi.Core.Data.Repository.Infra;
using BrainrotApi.Core.Security;
using BrainrotApi.Infrastructure.Object.DataTransfer.Infra;
using BrainrotApi.Infrastructure.Util;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace BrainrotApi.Infrastructure.Service.Infra;

/// <summary>
///     登录会话的签发、校验与吊销
/// </summary>
/// <remarks>
///     对应 new-api: service/auth_session.go。
///     这里只实现"签发 / 校验 / 全量吊销"，刷新令牌轮换（previous_refresh_hash）暂未实现，
///     相关列已映射但不会被写入。
/// </remarks>
/// <param name="userRepository">用户查询</param>
/// <param name="userSessionRepository">会话读写</param>
/// <param name="jwtService">访问令牌签发</param>
/// <param name="authOptions">认证配置</param>
/// <param name="logger">日志器</param>
/// <param name="httpContextAccessor">HTTP 上下文，用于取登录来源与写会话 cookie</param>
/// <param name="sessionCookieService">会话 cookie 读写</param>
public class AuthSessionService(
    UserRepository userRepository,
    UserSessionRepository userSessionRepository,
    JwtService jwtService,
    IOptions<AuthOptions> authOptions,
    ILogger<AuthSessionService> logger,
    IHttpContextAccessor httpContextAccessor,
    SessionCookieService sessionCookieService)
{
    /// <summary>
    ///     用用户名与密码登录：校验凭据、创建会话、下发 cookie，并组装响应
    /// </summary>
    /// <remarks>
    ///     对应 new-api: controller/user.go 的 <c>Login</c> 加 <c>writeLoginResponse</c>。
    ///     控制器只负责把参数递进来，HTTP 相关的取来源信息、写 cookie、组装响应体都收在这里，
    ///     这样控制器保持一行调用，和 TrollArchive 的分工一致。
    ///     用户名字段允许填邮箱，命中唯一账号才通过（多个同邮箱账号视为歧义）。
    ///     密码登录加密（password_encrypted）未实现，只接受明文密码。
    /// </remarks>
    /// <param name="username">用户名或邮箱</param>
    /// <param name="password">明文密码</param>
    /// <returns>登录响应：访问令牌、会话信息与当前用户</returns>
    public async Task<LoginResponse> LoginAsync(string username, string password)
    {
        username = username.Trim();
        if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
            throw new AuthException("用户名或密码不正确，或用户已被禁用。");

        var user = await userRepository.GetByUsernameAsync(username);
        if (user == null && username.Contains('@'))
            user = await userRepository.GetByEmailAsync(username);

        // 用户不存在、无密码、密码不符、账号被禁用：对外一律同一个文案，不泄露账号是否存在
        if (user == null
            || string.IsNullOrEmpty(user.Password)
            || !PasswordHasher.Verify(password, user.Password)
            || user.Status != UserStatus.Enabled)
            throw new AuthException("用户名或密码不正确，或用户已被禁用。");

        var http = httpContextAccessor.HttpContext
                   ?? throw new InvalidOperationException("当前请求没有 HttpContext。");

        var bundle = await CreateLoginSessionAsync(
            user.Id,
            "password",
            http.Connection.RemoteIpAddress?.ToString() ?? string.Empty,
            http.Request.Headers.UserAgent.ToString());

        // 刷新令牌只进 httpOnly cookie，不出现在响应体里
        sessionCookieService.WriteRefresh(http.Response, bundle.RefreshToken, bundle.Session.ExpiresAt);

        return ToLoginResponse(bundle, user);
    }

    /// <summary>
    ///     把登录凭据与用户实体组装成对外响应
    /// </summary>
    /// <param name="bundle">登录凭据</param>
    /// <param name="user">用户实体</param>
    /// <returns>登录响应</returns>
    private static LoginResponse ToLoginResponse(AuthBundle bundle, UserEntity user)
    {
        return new LoginResponse
        {
            AccessToken = bundle.AccessToken,
            TokenType = bundle.TokenType,
            AccessExpiresAt = bundle.AccessExpiresAt,
            Session = new SessionResponse
            {
                Sid = bundle.Session.Sid,
                Current = true,
                LoginMethod = bundle.Session.LoginMethod,
                Ip = bundle.Session.Ip,
                UserAgent = bundle.Session.UserAgent,
                CreatedAt = bundle.Session.CreatedAt,
                LastActiveAt = bundle.Session.LastActiveAt,
                ExpiresAt = bundle.Session.ExpiresAt
            },
            User = new UserResponse
            {
                Id = user.Id,
                Username = user.Username,
                DisplayName = user.DisplayName,
                Role = user.Role,
                RoleId = user.RoleId,
                Status = (int)user.Status,
                Email = user.Email,
                Quota = user.Quota,
                UsedQuota = user.UsedQuota,
                RequestCount = user.RequestCount,
                Setting = user.Setting
            }
        };
    }

    /// <summary>
    ///     为用户创建登录会话并签发访问令牌
    /// </summary>
    /// <param name="userId">用户 id</param>
    /// <param name="loginMethod">登录方式</param>
    /// <param name="ip">登录来源 IP</param>
    /// <param name="userAgent">登录来源 User-Agent</param>
    /// <returns>访问令牌、刷新令牌与会话信息</returns>
    public async Task<AuthBundle> CreateLoginSessionAsync(int userId, string loginMethod, string ip, string userAgent)
    {
        var user = await userRepository.GetByIdAsync(userId)
                   ?? throw new AuthException("用户不存在。");

        if (user.Status != UserStatus.Enabled)
            throw new AuthException("用户已被禁用。");

        if (user.AuthVersion <= 0)
            throw new AuthException("用户认证版本无效。");

        var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        if (await userSessionRepository.CountActiveAsync(userId, now) >= authOptions.Value.ActiveSessionLimit)
            throw new AuthException("活动会话数已达上限，请先退出其他设备。");

        if (await userSessionRepository.CountCreatedSinceAsync(userId, now - authOptions.Value.IssuanceWindowSeconds)
            >= authOptions.Value.IssuanceLimit)
            throw new AuthException("登录过于频繁，请稍后再试。");

        var refreshSecret = GenerateRefreshSecret();
        var session = new UserSessionEntity
        {
            Sid = Guid.NewGuid().ToString(),
            UserId = userId,
            Version = 1,
            UserAuthVersion = user.AuthVersion,
            Status = UserSessionStatus.Active,
            RefreshHash = HashRefreshSecret(refreshSecret),
            LoginMethod = string.IsNullOrWhiteSpace(loginMethod) ? "unknown" : loginMethod,
            Ip = Truncate(ip, 64),
            UserAgent = Truncate(userAgent, 512),
            CreatedAt = now,
            LastActiveAt = now,
            ExpiresAt = now + authOptions.Value.LoginSessionTtlMinutes * 60L
        };

        if (!await userSessionRepository.CreateAsync(session))
            throw new AuthException("会话写入失败。");

        var (token, accessExpiresAt) = jwtService.IssueAccessToken(
            new AuthIdentity(userId, session.Sid, session.UserAuthVersion, session.Version));

        logger.LogInformation("用户 {UserId} 登录成功，会话 {Sid}", userId, session.Sid);

        return new AuthBundle(
            token,
            "Bearer",
            accessExpiresAt,
            new LoginSessionView(
                session.Sid,
                session.LoginMethod,
                session.Ip,
                session.UserAgent,
                session.CreatedAt,
                session.LastActiveAt,
                session.ExpiresAt),
            $"{session.Sid}.{refreshSecret}");
    }

    /// <summary>
    ///     校验会话是否仍然有效，并取出对应的用户
    /// </summary>
    /// <param name="identity">令牌中解析出的身份</param>
    /// <returns>会话与用户</returns>
    public async Task<(UserSessionEntity Session, UserEntity User)> ValidateLoginSessionAsync(AuthIdentity identity)
    {
        var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        var session = await userSessionRepository.GetBySidAsync(identity.SessionId)
                      ?? throw new AuthException("登录会话无效。");

        if (session.UserId != identity.UserId
            || session.Status != UserSessionStatus.Active
            || session.RevokedAt != 0
            || session.ExpiresAt <= now
            || session.Version != identity.SessionVersion
            || session.UserAuthVersion != identity.UserAuthVersion)
            throw new AuthException("登录会话已失效。");

        var user = await userRepository.GetByIdAsync(identity.UserId)
                   ?? throw new AuthException("登录会话无效。");

        // 用户表上的认证版本是最终裁决：改密码、改权限后旧令牌在这里被拒
        if (user.Status != UserStatus.Enabled || user.AuthVersion != identity.UserAuthVersion)
            throw new AuthException("登录会话已失效。");

        return (session, user);
    }

    /// <summary>
    ///     吊销用户的全部会话
    /// </summary>
    /// <param name="userId">用户 id</param>
    /// <param name="reason">吊销原因</param>
    /// <returns>受影响的行数</returns>
    public async Task<int> RevokeAllUserSessionsAsync(int userId, string reason)
    {
        var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        var affected = await userSessionRepository.RevokeAllAsync(userId, reason, now);
        logger.LogInformation("用户 {UserId} 的 {Count} 个会话被吊销，原因 {Reason}", userId, affected, reason);
        return affected;
    }

    /// <summary>
    ///     使该用户已签发的全部凭证立即失效：认证版本自增并吊销现有会话
    /// </summary>
    /// <param name="userId">用户 id</param>
    /// <param name="reason">变更原因</param>
    public async Task AdvanceUserAuthVersionAsync(int userId, string reason)
    {
        if (!await userRepository.AdvanceAuthVersionAsync(userId))
            throw new AuthException("用户不存在或认证版本更新失败。");

        await RevokeAllUserSessionsAsync(userId, reason);
    }

    private static string GenerateRefreshSecret() =>
        Convert.ToBase64String(RandomNumberGenerator.GetBytes(48))
            .Replace('+', '-').Replace('/', '_').TrimEnd('=');

    private static string HashRefreshSecret(string secret) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(secret))).ToLowerInvariant();

    private static string Truncate(string value, int maxLength) =>
        value.Length <= maxLength ? value : value[..maxLength];
}
