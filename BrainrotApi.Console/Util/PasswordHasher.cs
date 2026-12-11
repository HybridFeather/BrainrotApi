namespace BrainrotApi.Console.Util;

/// <summary>
/// 密码哈希：bcrypt，代价因子固定 10
/// </summary>
public static class PasswordHasher
{
    /// <summary>
    /// bcrypt 代价因子，与 new-api 存量哈希的 <c>$2a$10$</c> 一致
    /// </summary>
    public const int WorkFactor = 10;

    /// <summary>
    /// 生成密码哈希：<c>$2a$10$...</c>
    /// </summary>
    /// <param name="password">明文密码</param>
    /// <returns>bcrypt 哈希</returns>
    public static string Hash(string password)
    {
        if (string.IsNullOrEmpty(password))
            throw new ArgumentException("密码不能为空。", nameof(password));

        return BCrypt.Net.BCrypt.HashPassword(password, WorkFactor);
    }

    /// <summary>
    /// 校验明文密码与库中哈希是否匹配
    /// </summary>
    /// <param name="password">客户端提交的明文密码</param>
    /// <param name="hash">数据库中存的哈希</param>
    /// <returns>匹配返回 true</returns>
    /// <remarks>代价因子从哈希字符串里读，不在代码里写死；因此存量 <c>$2a$10$</c> 与将来换因子的哈希都能校验。</remarks>
    public static bool Verify(string password, string hash)
    {
        if (string.IsNullOrEmpty(password) || string.IsNullOrEmpty(hash)) return false;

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
