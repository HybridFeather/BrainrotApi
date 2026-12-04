using System.Security.Cryptography;
using System.Text;
using BrainrotApi.Core.Data.Entity.Infra;
using BrainrotApi.Core.Data.Repository.Infra;
using Microsoft.Extensions.Logging;

namespace BrainrotApi.Core.Security;

/// <summary>
/// 个人访问令牌（PAT）查询：把 Authorization 里的明文换成令牌记录和所属用户
/// </summary>
public class AccessTokenResolver(
    UserAccessTokenRepository tokenRepository,
    UserRepository userRepository,
    ILogger<AccessTokenResolver> logger)
{
    /// <summary>
    /// 按指纹查令牌，再带出所属用户
    /// </summary>
    /// <param name="raw">Authorization 头里的原始凭据</param>
    /// <returns>指纹、令牌记录、用户与失败原因；只有指纹是恒有的</returns>
    public async Task<AccessTokenLookup> ResolveAsync(string raw)
    {
        var fingerprint = Fingerprint(raw);
        if (fingerprint.Length == 0) return AccessTokenLookup.Empty;

        UserAccessTokenEntity? token;
        try
        {
            token = await tokenRepository.GetByTokenHashAsync(fingerprint);
        }
        catch (Exception exception)
        {
            // 库故障不能当成"令牌不存在"，否则真令牌会被判成匿名
            logger.LogError(exception, "查询访问令牌失败：{Fingerprint}", fingerprint);
            return new AccessTokenLookup(fingerprint, null, null, AccessTokenLookupError.DatabaseError);
        }

        if (token is null) return new AccessTokenLookup(fingerprint, null, null, AccessTokenLookupError.None);

        UserEntity? user;
        try
        {
            user = await userRepository.GetByIdAsync(token.UserId);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "查询访问令牌所属用户失败：{UserId}", token.UserId);
            return new AccessTokenLookup(fingerprint, token, null, AccessTokenLookupError.DatabaseError);
        }

        if (user is null) return new AccessTokenLookup(fingerprint, token, null, AccessTokenLookupError.UserNotFound);

        // 过期与否由调用方决定放不放行；这里只把状态带出去，令牌主人仍然要知道
        if (token.ExpiresAt > 0 && token.ExpiresAt <= DateTimeOffset.UtcNow.ToUnixTimeSeconds())
            return new AccessTokenLookup(fingerprint, token, user, AccessTokenLookupError.Expired);

        return new AccessTokenLookup(fingerprint, token, user, AccessTokenLookupError.None);
    }

    /// <summary>
    /// 计算令牌指纹：明文去掉尾随空格后取 SHA-256，小写十六进制
    /// </summary>
    /// <param name="raw">令牌明文</param>
    /// <returns>指纹；明文为空时返回空串</returns>
    private static string Fingerprint(string raw)
    {
        // 与 new-api 一致：PostgreSQL 的 CHAR 列会把值补空格，尾随空格先抹掉再算指纹
        var normalized = raw.TrimEnd(' ');
        if (normalized.Length == 0) return string.Empty;

        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(normalized))).ToLowerInvariant();
    }
}

/// <summary>
/// 一次访问令牌查询的结果
/// </summary>
/// <param name="Fingerprint">令牌指纹，任何情况下都有值</param>
/// <param name="Token">命中的令牌记录，没查到为 null</param>
/// <param name="User">令牌所属用户，查不到为 null</param>
/// <param name="Error">失败原因，取 <see cref="AccessTokenLookupError"/> 里的常量</param>
public record AccessTokenLookup(string Fingerprint, UserAccessTokenEntity? Token, UserEntity? User, string Error)
{
    /// <summary>
    /// 空结果，表示头里没有可解析的凭据
    /// </summary>
    public static AccessTokenLookup Empty { get; } = new(string.Empty, null, null, AccessTokenLookupError.None);
}

/// <summary>
/// 访问令牌查询的失败原因
/// </summary>
public static class AccessTokenLookupError
{
    /// <summary>
    /// 没有失败
    /// </summary>
    public const string None = "";

    /// <summary>
    /// 令牌已过期
    /// </summary>
    public const string Expired = "expired";

    /// <summary>
    /// 查询过程中数据库故障
    /// </summary>
    public const string DatabaseError = "database_error";

    /// <summary>
    /// 令牌记录存在，但所属用户查不到
    /// </summary>
    public const string UserNotFound = "user_not_found";
}
