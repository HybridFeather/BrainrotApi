using System.Security.Cryptography;
using System.Text;
using BrainrotApi.Console.Object.DataTransfer.Auth;
using BrainrotApi.Console.Repository.Infra;
using BrainrotApi.Console.Service.Infra;
using BrainrotApi.Console.Util;
using BrainrotApi.Core.Constant;
using BrainrotApi.Core.Data.Entity.Infra;
using BrainrotApi.Core.Data.Repository.Infra;
using BrainrotApi.Core.Object.Business;
using BrainrotApi.Core.Security;
using BrainrotApi.Core.Setting;
using Microsoft.Extensions.Options;

namespace BrainrotApi.Console.Service;

/// <summary>
/// 登录会话的签发、校验与吊销
/// </summary>
public class AuthService(
    ILogger<AuthService> logger,
    UserRepository userRepository,
    UserSessionRepository userSessionRepository,
    TwoFactorRepository twoFactorRepository,
    AuthFlowRepository authFlowRepository,
    JwtService jwtService,
    IOptions<AuthOptions> authOptions,
    IHttpContextAccessor httpContextAccessor,
    SessionCookieService sessionCookieService)
{
    /// <summary>
    /// 用用户名与密码登录：校验凭据、创建会话、下发 cookie，并组装响应
    /// </summary>
    /// <returns>登录响应：访问令牌、会话信息与当前用户</returns>
    public async Task<LoginResponse> LoginAsync(LoginRequest request)
    {
        var username = request.Username.Trim();
        var password = request.Password;
        if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
            throw new AuthException("用户名或密码不正确，或用户已被禁用。");

        var user = await userRepository.GetByUsernameAsync(username);
        if (user == null && username.Contains('@'))
            user = await userRepository.GetByEmailAsync(username);

        // 用户不存在、无密码、密码不符、账号被禁用：对外一律同一个文案，不泄露账号是否存在
        if (user == null
            || string.IsNullOrEmpty(user.Password)
            || !PasswordHasher.Verify(password, user.Password)
            || user.Status != UserStatusEnum.Enabled)
            throw new AuthException("用户名或密码不正确，或用户已被禁用。");

        var http = httpContextAccessor.HttpContext
                   ?? throw new InvalidOperationException("当前请求没有 HttpContext。");

        // 开了两步验证的用户，这一步不发会话，只发一个登录流程令牌
        var twoFactor = await twoFactorRepository.GetByUserIdAsync(user.Id);
        if (twoFactor is { IsEnabled: true, DeletedAt: null })
            return await CreateTwoFactorFlowAsync(user);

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
    /// 把登录凭据与用户实体组装成对外响应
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
    /// 为用户创建登录会话并签发访问令牌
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

        if (user.Status != UserStatusEnum.Enabled)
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
    /// 校验会话是否仍然有效，并取出对应的用户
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
        if (user.Status != UserStatusEnum.Enabled || user.AuthVersion != identity.UserAuthVersion)
            throw new AuthException("登录会话已失效。");

        return (session, user);
    }

    /// <summary>
    /// 吊销用户的全部会话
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
    /// 使该用户已签发的全部凭证立即失效：认证版本自增并吊销现有会话
    /// </summary>
    /// <param name="userId">用户 id</param>
    /// <param name="reason">变更原因</param>
    public async Task AdvanceUserAuthVersionAsync(int userId, string reason)
    {
        if (!await userRepository.AdvanceAuthVersionAsync(userId))
            throw new AuthException("用户不存在或认证版本更新失败。");

        await RevokeAllUserSessionsAsync(userId, reason);
    }

    /// <summary>
    /// 用 cookie 里的刷新令牌换取新的访问令牌，同时轮换刷新令牌本身
    /// </summary>
    /// <returns>新的访问令牌、轮换后的会话信息与当前用户</returns>
    public async Task<LoginResponse> RefreshAsync()
    {
        var http = httpContextAccessor.HttpContext
                   ?? throw new InvalidOperationException("当前请求没有 HttpContext。");

        var rawRefreshToken = sessionCookieService.ReadRefresh(http.Request);
        if (string.IsNullOrEmpty(rawRefreshToken))
        {
            // 没有 cookie 就没什么可刷新的，顺手把残留的清掉
            sessionCookieService.ClearRefresh(http.Response);
            throw new AuthException("刷新令牌无效。");
        }

        var (sid, secret) = SplitRefreshToken(rawRefreshToken);
        if (sid.Length == 0 || secret.Length == 0)
        {
            sessionCookieService.ClearRefresh(http.Response);
            throw new AuthException("刷新令牌无效。");
        }

        var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        var session = await userSessionRepository.GetBySidAsync(sid)
                      ?? throw new AuthException("登录会话无效。");

        if (session.Status != UserSessionStatus.Active
            || session.RevokedAt != 0
            || session.ExpiresAt <= now)
        {
            sessionCookieService.ClearRefresh(http.Response);
            throw new AuthException("登录会话已失效。");
        }

        // 新指纹直接命中；否则再认上一代，给并发刷新留一个宽限窗口
        var secretHash = HashRefreshSecret(secret);
        var accepted = secretHash == session.RefreshHash
                       || (session.PreviousRefreshHash.Length > 0
                           && secretHash == session.PreviousRefreshHash
                           && session.PreviousValidUntil > now);
        if (!accepted)
        {
            sessionCookieService.ClearRefresh(http.Response);
            throw new AuthException("刷新令牌无效。");
        }

        var user = await userRepository.GetByIdAsync(session.UserId)
                   ?? throw new AuthException("登录会话无效。");

        if (user.Status != UserStatusEnum.Enabled || user.AuthVersion != session.UserAuthVersion)
        {
            sessionCookieService.ClearRefresh(http.Response);
            throw new AuthException("登录会话已失效。");
        }

        // 每次刷新都换一把新的刷新令牌，旧的降级为上一代并在宽限期后失效
        var nextSecret = GenerateRefreshSecret();
        var updated = await userSessionRepository.UpdateRefreshAsync(
            sid, HashRefreshSecret(nextSecret), session.RefreshHash, now + RefreshGraceSeconds, now);
        if (updated <= 0) throw new AuthException("会话更新失败。");

        var (token, accessExpiresAt) = jwtService.IssueAccessToken(
            new AuthIdentity(session.UserId, session.Sid, session.UserAuthVersion, session.Version));

        var refreshToken = $"{sid}.{nextSecret}";
        sessionCookieService.WriteRefresh(http.Response, refreshToken, session.ExpiresAt);

        logger.LogInformation("用户 {UserId} 刷新登录会话 {Sid} 成功", session.UserId, sid);

        var bundle = new AuthBundle(
            token,
            "Bearer",
            accessExpiresAt,
            new LoginSessionView(
                session.Sid,
                session.LoginMethod,
                session.Ip,
                session.UserAgent,
                session.CreatedAt,
                now,
                session.ExpiresAt),
            refreshToken);

        return ToLoginResponse(bundle, user);
    }

    /// <summary>
    /// 退出登录：优先按访问令牌定位会话，令牌已过期时退回刷新令牌
    /// </summary>
    /// <returns>被吊销的会话标识；没有可吊销的会话时为空串</returns>
    public async Task<LogoutResponse> LogoutAsync()
    {
        var http = httpContextAccessor.HttpContext
                   ?? throw new InvalidOperationException("当前请求没有 HttpContext。");

        var sid = string.Empty;

        // 访问令牌过期了也要能退出，所以这里只看签名是否成立，不管会话还活着没有
        var accessToken = ExtractBearerToken(http.Request.Headers.Authorization.ToString());
        var (identity, isSessionToken, _) = jwtService.ParseAccessToken(accessToken);
        if (isSessionToken && identity is not null) sid = identity.SessionId;

        if (sid.Length == 0)
        {
            var rawRefreshToken = sessionCookieService.ReadRefresh(http.Request);
            if (!string.IsNullOrEmpty(rawRefreshToken)) sid = SplitRefreshToken(rawRefreshToken).Sid;
        }

        var revoked = false;
        if (sid.Length > 0)
        {
            var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            revoked = await userSessionRepository.RevokeBySidAsync(sid, "logout", now);
            if (revoked) logger.LogInformation("会话 {Sid} 已退出登录", sid);
        }

        sessionCookieService.ClearRefresh(http.Response);

        return new LogoutResponse { RevokedSid = sid, CookieCleared = true };
    }

    /// <summary>
    /// 密码已通过、还差两步验证码时，开一条登录流程等用户填码
    /// </summary>
    /// <param name="user">已通过密码校验的用户</param>
    /// <returns>只带流程令牌的响应，不含访问令牌与 cookie</returns>
    private async Task<LoginResponse> CreateTwoFactorFlowAsync(UserEntity user)
    {
        var now = DateTimeOffset.UtcNow;
        var expiresAt = now.AddMinutes(LoginFlowMinutes);
        var rawToken = GenerateRefreshSecret();

        var flow = new AuthFlowEntity
        {
            TokenHash = HashRefreshSecret(rawToken),
            Purpose = LoginFlowPurpose,
            UserId = user.Id,
            CreatedAt = now.UtcDateTime,
            ExpiresAt = expiresAt.UtcDateTime
        };

        if (!await authFlowRepository.InsertAsync(flow))
            throw new AuthException("登录流程写入失败。");

        logger.LogInformation("用户 {UserId} 开了两步验证，等待验证码", user.Id);

        return new LoginResponse
        {
            Requires2Fa = true,
            FlowToken = rawToken,
            FlowExpiresAt = expiresAt.ToUnixTimeSeconds()
        };
    }

    /// <summary>
    /// 校验两步验证码，通过后真正建会话并下发 cookie
    /// </summary>
    /// <param name="request">登录流程令牌与用户填的验证码</param>
    /// <returns>访问令牌、会话信息与当前用户</returns>
    public async Task<LoginResponse> VerifyTwoFactorAsync(TwoFactorVerifyRequest request)
    {
        var tokenHash = HashRefreshSecret(request.FlowToken);
        var flow = await authFlowRepository.GetByTokenHashAsync(tokenHash)
                   ?? throw new AuthException("登录流程无效。");

        if (flow.Purpose != LoginFlowPurpose || flow.ConsumedAt != DateTime.MinValue)
            throw new AuthException("登录流程无效。");

        if (flow.ExpiresAt <= DateTimeOffset.UtcNow.UtcDateTime)
            throw new AuthException("登录流程已过期，请重新登录。");

        var twoFactor = await twoFactorRepository.GetByUserIdAsync(flow.UserId);
        if (twoFactor is not { IsEnabled: true } || twoFactor.DeletedAt is not null)
            throw new AuthException("两步验证未开启。");

        if (!TotpVerifier.Verify(twoFactor.Secret, request.Code, DateTimeOffset.UtcNow.ToUnixTimeSeconds()))
        {
            logger.LogInformation("用户 {UserId} 两步验证码不正确", flow.UserId);
            throw new AuthException("验证码不正确。");
        }

        // 同一条登录流程只能用一次，先占坑再建会话
        if (!await authFlowRepository.ConsumeAsync(tokenHash, DateTime.UtcNow))
            throw new AuthException("登录流程无效。");

        var http = httpContextAccessor.HttpContext
                   ?? throw new InvalidOperationException("当前请求没有 HttpContext。");

        var bundle = await CreateLoginSessionAsync(
            flow.UserId,
            "password_2fa",
            http.Connection.RemoteIpAddress?.ToString() ?? string.Empty,
            http.Request.Headers.UserAgent.ToString());

        sessionCookieService.WriteRefresh(http.Response, bundle.RefreshToken, bundle.Session.ExpiresAt);

        var user = await userRepository.GetByIdAsync(flow.UserId)
                   ?? throw new AuthException("用户不存在。");

        logger.LogInformation("用户 {UserId} 通过两步验证登录成功", flow.UserId);

        return ToLoginResponse(bundle, user);
    }

    /// <summary>
    /// 拆开刷新令牌，格式是 <c>会话标识.密钥</c>
    /// </summary>
    /// <param name="rawRefreshToken">刷新令牌原文</param>
    /// <returns>会话标识与密钥；形状不对时两者都是空串</returns>
    private static (string Sid, string Secret) SplitRefreshToken(string rawRefreshToken)
    {
        var dot = rawRefreshToken.IndexOf('.');
        if (dot <= 0 || dot == rawRefreshToken.Length - 1) return (string.Empty, string.Empty);

        return (rawRefreshToken[..dot], rawRefreshToken[(dot + 1)..]);
    }

    /// <summary>
    /// 从 Authorization 头里取出凭据，兼容带 Bearer 前缀和不带前缀两种写法
    /// </summary>
    /// <param name="header">Authorization 头的原始值</param>
    private static string ExtractBearerToken(string header)
    {
        header = header.Trim();
        if (header.Length == 0) return string.Empty;

        var parts = header.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length == 2 && parts[0].Equals("Bearer", StringComparison.OrdinalIgnoreCase)) return parts[1];

        return parts.Length == 1 ? parts[0] : string.Empty;
    }

    /// <summary>
    /// 上一代刷新令牌还能用多久，单位秒
    /// </summary>
    private const int RefreshGraceSeconds = 60;

    /// <summary>
    /// 登录流程的有效期，单位分钟
    /// </summary>
    private const int LoginFlowMinutes = 5;

    /// <summary>
    /// 登录流程的用途标识，写在 auth_flows 的 purpose 列
    /// </summary>
    private const string LoginFlowPurpose = "login_2fa";

    private static string GenerateRefreshSecret() =>
        Convert.ToBase64String(RandomNumberGenerator.GetBytes(48))
            .Replace('+', '-').Replace('/', '_').TrimEnd('=');

    private static string HashRefreshSecret(string secret) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(secret))).ToLowerInvariant();

    private static string Truncate(string value, int maxLength) =>
        value.Length <= maxLength ? value : value[..maxLength];
}
