using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using BrainrotApi.Core.Object.Business;
using BrainrotApi.Core.Setting;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace BrainrotApi.Console.Service.Infra;

/// <summary>
/// 管理面访问令牌的签发与解析
/// </summary>
public class JwtService(IOptions<AuthOptions> authOptions, IOptions<JwtOptions> jwtOptions)
{
    // 令牌只带会话标识和两个版本号，用户状态与权限每次请求回表查，
    // 这样改密码、改权限、踢下线能立即生效，不用等令牌过期。
    private const string SessionIdClaim = "sid";
    private const string UserAuthVersionClaim = "uv";
    private const string SessionVersionClaim = "sv";

    /// <summary>
    /// 签发管理面访问令牌
    /// </summary>
    /// <param name="identity">已确认的身份</param>
    /// <returns>令牌原文与过期时间（Unix 秒）</returns>
    public (string Token, long ExpiresAt) IssueAccessToken(AuthIdentity identity)
    {
        var now = DateTime.UtcNow;
        var expiresAt = now.AddMinutes(jwtOptions.Value.ExpiryMinutes);

        var claims = new[]
        {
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
    /// 解析访问令牌
    /// </summary>
    /// <param name="raw">Authorization 头中的原始值</param>
    /// <returns>身份、是否本系统的令牌、错误原因；不是本系统的令牌时三项全空</returns>
    public (AuthIdentity? Identity, bool Internal, string? Error) ParseAccessToken(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return (null, false, null);

        // MapInboundClaims 默认是 true：校验时会把 "sub" 改写成
        // http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier，
        // 后面按原名读声明就会拿到 null，令牌看着"校验失败"，实际是名字被换掉了。
        var handler = new JwtSecurityTokenHandler { MapInboundClaims = false };
        if (!handler.CanReadToken(raw)) return (null, false, null);

        try
        {
            var principal = handler.ValidateToken(raw, BuildValidationParameters(), out var parsed);
            if (parsed is not JwtSecurityToken token
                || token.Issuer != jwtOptions.Value.Issuer
                || !token.Audiences.Contains(jwtOptions.Value.Audience))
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

    /// <summary>
    /// 构造校验参数：签名、有效期、issuer、audience 四项全校验，容差 5 秒抵消两端时钟偏差
    /// </summary>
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

    /// <summary>
    /// 派生签名密钥，配置缺失时抛异常，不带着可被伪造的密钥对外服务
    /// </summary>
    private SymmetricSecurityKey GetSigningKey()
    {
        var secret = authOptions.Value.SessionSecret;
        if (string.IsNullOrWhiteSpace(secret))
            throw new InvalidOperationException("未配置 Auth:SessionSecret，会话密钥必须来自配置或环境变量 Auth__SessionSecret。");

        // 用会话密钥加固定盐派生签名密钥，盐只做域分隔，不是秘密
        return new SymmetricSecurityKey(HMACSHA256.HashData(
            Encoding.UTF8.GetBytes(secret),
            "d26199533a24e1a2357e465f04c0edc7343ef6c44fb64e959f5bd32d10b4600b"u8.ToArray()));
    }

    /// <summary>
    /// 取声明的字符串值
    /// </summary>
    /// <param name="principal">已解析的身份</param>
    /// <param name="type">声明名</param>
    private static string? ReadClaim(ClaimsPrincipal principal, string type) =>
        principal.Claims.FirstOrDefault(claim => claim.Type == type)?.Value;

    /// <summary>
    /// 取声明的整数值，缺失或格式不对按 0 处理
    /// </summary>
    /// <param name="principal">已解析的身份</param>
    /// <param name="type">声明名</param>
    private static long ReadLong(ClaimsPrincipal principal, string type) =>
        long.TryParse(ReadClaim(principal, type), out var value) ? value : 0;
}
