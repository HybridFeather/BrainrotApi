using System.Security.Cryptography;
using System.Text;

namespace BrainrotApi.Console.Util;

/// <summary>
/// TOTP（RFC 6238）校验：6 位验证码，30 秒一步，SHA-1
/// </summary>
public static class TotpVerifier
{
    /// <summary>
    /// 验证码位数
    /// </summary>
    private const int Digits = 6;

    /// <summary>
    /// 一步的秒数
    /// </summary>
    private const int StepSeconds = 30;

    /// <summary>
    /// 前后各允许偏移几步，抵消手机和服务器的时钟差
    /// </summary>
    private const int Window = 1;

    /// <summary>
    /// 校验用户填的验证码
    /// </summary>
    /// <param name="secret">Base32 编码的密钥，与绑定时的二维码内容一致</param>
    /// <param name="code">用户输入的验证码</param>
    /// <param name="now">当前 Unix 秒</param>
    /// <returns>落在允许窗口内返回 true</returns>
    public static bool Verify(string secret, string code, long now)
    {
        code = code.Trim();
        if (code.Length != Digits) return false;

        var key = DecodeBase32(secret);
        if (key.Length == 0) return false;

        var step = now / StepSeconds;
        for (var offset = -Window; offset <= Window; offset++)
        {
            if (FixedTimeEquals(Compute(step + offset, key), code)) return true;
        }

        return false;
    }

    /// <summary>
    /// 算出某一步的验证码
    /// </summary>
    /// <param name="step">从 Unix 起点算起的时间步</param>
    /// <param name="key">已解码的密钥</param>
    /// <returns>补足 6 位的验证码</returns>
    private static string Compute(long step, byte[] key)
    {
        // HMAC-SHA1 的输入就是时间步本身，8 字节大端
        var counter = BitConverter.GetBytes(step);
        if (BitConverter.IsLittleEndian) Array.Reverse(counter);

        using var hmac = new HMACSHA1(key);
        var hash = hmac.ComputeHash(counter);

        // 动态截断：用最后一个字节的低 4 位决定从哪开始取 4 个字节
        var offset = hash[^1] & 0x0F;
        var binary = ((hash[offset] & 0x7F) << 24)
                     | (hash[offset + 1] << 16)
                     | (hash[offset + 2] << 8)
                     | hash[offset + 3];

        return (binary % (int)Math.Pow(10, Digits)).ToString().PadLeft(Digits, '0');
    }

    /// <summary>
    /// 按 RFC 4648 解 Base32
    /// </summary>
    /// <param name="input">Base32 文本，允许带空格与填充等号</param>
    /// <returns>解码后的字节；含非法字符时返回空数组</returns>
    private static byte[] DecodeBase32(string input)
    {
        const string alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";

        var cleaned = new StringBuilder(input.Length);
        foreach (var c in input.ToUpperInvariant())
        {
            if (c is ' ' or '=') continue;
            if (!alphabet.Contains(c)) return [];
            cleaned.Append(c);
        }

        var bytes = new List<byte>(cleaned.Length * 5 / 8);
        var buffer = 0;
        var bits = 0;

        foreach (var c in cleaned.ToString())
        {
            // 每次塞 5 位进来，凑满 8 位就吐一个字节
            buffer = (buffer << 5) | alphabet.IndexOf(c);
            bits += 5;

            if (bits < 8) continue;
            bits -= 8;
            bytes.Add((byte)((buffer >> bits) & 0xFF));
        }

        return [.. bytes];
    }

    /// <summary>
    /// 定长比较，不因为提前返回泄露差异
    /// </summary>
    /// <param name="left">左边字符串</param>
    /// <param name="right">右边字符串</param>
    private static bool FixedTimeEquals(string left, string right) =>
        CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(left),
            Encoding.UTF8.GetBytes(right));
}
