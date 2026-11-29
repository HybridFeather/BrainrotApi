using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using BrainrotApi.Core.Security;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace BrainrotApi.Infrastructure.Service.Infra;

/// <summary>
///     管理面访问令牌的签发与解析
/// </summary>
/// <remarks>
///     对应 new-api: service/auth_token.go。
///     令牌只是把会话标识与两个版本号带到服务端的载体，真正的判定在 <see cref="AuthSessionService" />。
///     签名密钥由 <see cref="AuthOptions.SessionSecret" /> 经 HMAC 派生，不单独配置密钥。
/// </remarks>
/// <param name="authOptions">认证配置</param>
/// <param name="jwtOptions">令牌格式配置</param>
public class JwtService(IOptions<AuthOptions> authOptions, IOptions<JwtConfig> jwtOptions)
{
    private const string SessionIdClaim = "sid";
    private const string UserAuthVersionClaim = "uv";
    private const string SessionVersionClaim = "sv";
    private const string TokenUseClaim = "token_use";

    // token_use 声明的取值：这个令牌的用途是「管理面访问令牌」。
    // 它回答的是"令牌用来做什么"，不是"在哪个端用"，所以取名 access 而不是 dashboard。
    // 值沿用 "dashboard"（new-api 用 "access"），语义一致，改值会破坏已签发令牌的兼容性。
    // 同一套签名体系下还可能有其他用途，例如 new-api 的 security_proof（敏感操作的一次性证明）；
    // 解析时靠这个声明区分，避免把证明令牌当成长期访问凭证使用。
    private const string AccessTokenUse = "dashboard";

    /// <summary>
    ///     签发管理面访问令牌
    /// </summary>
    /// <param name="identity">已确认的身份</param>
    /// <returns>令牌原文与过期时间（Unix 秒）</returns>
    public (string Token, long ExpiresAt) IssueAccessToken(AuthIdentity identity)
    {
        var now = DateTime.UtcNow;
        var expiresAt = now.AddMinutes(jwtOptions.Value.ExpiryMinutes);

        var claims = new[]
        {
            new Claim(TokenUseClaim, AccessTokenUse),
            new Claim(SessionIdClaim, identity.SessionId),
            new Claim(UserAuthVersionClaim, identity.UserAuthVersion.ToString()),
            new Claim(SessionVersionClaim, identity.SessionVersion.ToString()),
            new Claim(JwtRegisteredClaimNames.Sub, identity.UserId.ToString()),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        var token = new JwtSecurityToken(
            jwtOptions.Value.Issuer,
            jwtOptions.Value.Audience,
            claims,
            notBefore: now.AddSeconds(-5),
            expires: expiresAt,
            signingCredentials: new SigningCredentials(GetSigningKey(), SecurityAlgorithms.HmacSha256));

        return (new JwtSecurityTokenHandler().WriteToken(token), new DateTimeOffset(expiresAt).ToUnixTimeSeconds());
    }

    /// <summary>
    ///     解析管理面访问令牌
    /// </summary>
    /// <param name="raw">Authorization 头中的原始值</param>
    /// <returns>
    ///     <c>Identity</c> 解析成功时有值；<c>Internal</c> 表示该值形如本系统签发的令牌；
    ///     <c>Error</c> 在 Internal 为 true 且校验失败时有值。非本系统令牌三者都不会命中。
    /// </returns>
    public (AuthIdentity? Identity, bool Internal, string? Error) ParseDashboardAccessToken(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return (null, false, null);

        var handler = new JwtSecurityTokenHandler();
        if (!handler.CanReadToken(raw)) return (null, false, null);

        try
        {
            var principal = handler.ValidateToken(raw, BuildValidationParameters(), out var parsed);
            if (parsed is not JwtSecurityToken token
                || token.Issuer != jwtOptions.Value.Issuer
                || !token.Audiences.Contains(jwtOptions.Value.Audience)
                || ReadClaim(principal, TokenUseClaim) != AccessTokenUse)
                return (null, false, null);

            var userIdText = ReadClaim(principal, JwtRegisteredClaimNames.Sub);
            var sessionId = ReadClaim(principal, SessionIdClaim);
            var userAuthVersion = ReadLong(principal, UserAuthVersionClaim);
            var sessionVersion = ReadLong(principal, SessionVersionClaim);

            if (!int.TryParse(userIdText, out var userId) || userId <= 0
                || string.IsNullOrEmpty(sessionId)
                || userAuthVersion <= 0
                || sessionVersion <= 0)
                return (null, true, "authentication token is invalid");

            return (new AuthIdentity(userId, sessionId, userAuthVersion, sessionVersion), true, null);
        }
        catch (Exception exception)
        {
            // 形态像本系统的令牌但校验失败：签名、有效期、issuer/audience 任一项不符
            return (null, true, exception.Message);
        }
    }

    private TokenValidationParameters BuildValidationParameters()
    {
        return new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtOptions.Value.Issuer,
            ValidAudience = jwtOptions.Value.Audience,
            IssuerSigningKey = GetSigningKey(),
            ClockSkew = TimeSpan.FromSeconds(5)
        };
    }

    private SymmetricSecurityKey GetSigningKey()
    {
        var secret = authOptions.Value.SessionSecret;
        if (string.IsNullOrWhiteSpace(secret))
            throw new InvalidOperationException("未配置 Auth:SessionSecret，会话密钥必须来自配置或环境变量 Auth__SessionSecret。");

        // 与 new-api 一致：用会话密钥按用途派生签名密钥，不同用途互不通用
        return new SymmetricSecurityKey(HMACSHA256.HashData(
            Encoding.UTF8.GetBytes(secret),
            Encoding.UTF8.GetBytes("brainrot-api/auth/dashboard/v1")));
    }

    private static string? ReadClaim(ClaimsPrincipal principal, string type) =>
        principal.Claims.FirstOrDefault(claim => claim.Type == type)?.Value;

    private static long ReadLong(ClaimsPrincipal principal, string type) =>
        long.TryParse(ReadClaim(principal, type), out var value) ? value : 0;
}
