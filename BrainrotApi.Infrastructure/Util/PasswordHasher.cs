namespace BrainrotApi.Infrastructure.Util;

/// <summary>
///     密码哈希校验
/// </summary>
/// <remarks>
///     对应 new-api: common/crypto.go 的 <c>ValidatePasswordAndHash</c>。
///     new-api 用 bcrypt（DefaultCost）存哈希，这里必须用同一种算法校验，
///     换成 ASP.NET Core 的 PBKDF2 会导致存量密码全部失效。
///     argon2id 前缀的哈希暂不支持，遇到时明确抛错而不是返回"密码错误"。
///     纯函数：只依赖入参，不读配置、不碰 IO。
/// </remarks>
public static class PasswordHasher
{
    private const string Argon2IdPrefix = "$argon2id$";

    /// <summary>
    ///     校验明文密码与库中哈希是否匹配
    /// </summary>
    /// <param name="password">客户端提交的明文密码</param>
    /// <param name="hash">数据库中存的哈希</param>
    /// <returns>匹配返回 true</returns>
    public static bool Verify(string password, string hash)
    {
        if (string.IsNullOrEmpty(password) || string.IsNullOrEmpty(hash)) return false;

        if (hash.StartsWith(Argon2IdPrefix, StringComparison.Ordinal))
            throw new NotSupportedException("argon2id 密码哈希尚未支持，当前只能校验 bcrypt。");

        try
        {
            return BCrypt.Net.BCrypt.Verify(password, hash);
        }
        catch (BCrypt.Net.SaltParseException)
        {
            // 库里的值不是合法 bcrypt 哈希，按凭据无效处理
            return false;
        }
    }
}
