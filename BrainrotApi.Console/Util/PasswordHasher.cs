namespace BrainrotApi.Console.Util;

/// <summary>
/// 密码哈希校验
/// </summary>
public static class PasswordHasher
{
    private const string Argon2IdPrefix = "$argon2id$";

    /// <summary>
    /// 校验明文密码与库中哈希是否匹配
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
