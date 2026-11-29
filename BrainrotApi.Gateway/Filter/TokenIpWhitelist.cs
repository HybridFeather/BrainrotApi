using System.Net;
using System.Net.Sockets;
using BrainrotApi.Core.Data.Entity.Gateway;

namespace BrainrotApi.Gateway.Filter;

/// <summary>
///     令牌 IP 白名单的判定
/// </summary>
/// <remarks>
///     对应 new-api: model/token.go 的 <c>GetIpLimits</c> 加 common/ip.go 的 <c>IsIpInCIDRList</c>。
///     <para>
///         白名单存在 <c>gateway_tokens.allow_ips</c>，是**换行分隔**的文本，允许混写单 IP 与 CIDR，
///         条目里的逗号和空白会被忽略。空值表示不限制。
///     </para>
/// </remarks>
public static class TokenIpWhitelist
{
    /// <summary>
    ///     判断某个客户端 IP 是否被白名单放行
    /// </summary>
    /// <param name="allowIps">令牌里的 allow_ips 原文</param>
    /// <param name="clientIp">客户端 IP</param>
    /// <returns>白名单为空、或 IP 命中任一条目时返回 true</returns>
    public static bool IsAllowed(string allowIps, IPAddress? clientIp)
    {
        var entries = ParseEntries(allowIps);

        // 没配白名单就是不限制
        if (entries.Count == 0) return true;

        // 配了白名单但解析不出客户端 IP，必须拒绝而不是放行
        if (clientIp is null) return false;

        var candidate = Normalize(clientIp);

        foreach (var entry in entries)
        {
            if (Matches(entry, candidate)) return true;
        }

        return false;
    }

    /// <summary>
    ///     把 allow_ips 原文拆成条目列表
    /// </summary>
    /// <param name="allowIps">原文</param>
    /// <returns>条目列表；没有有效条目时为空</returns>
    private static List<string> ParseEntries(string allowIps)
    {
        if (string.IsNullOrWhiteSpace(allowIps)) return [];

        return allowIps
            .Replace(" ", string.Empty, StringComparison.Ordinal)
            .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(entry => entry.Replace(",", string.Empty, StringComparison.Ordinal))
            .Where(entry => entry.Length > 0)
            .ToList();
    }

    /// <summary>
    ///     判断单个条目是否匹配客户端 IP
    /// </summary>
    /// <param name="entry">单 IP 或 CIDR</param>
    /// <param name="candidate">已归一化的客户端 IP</param>
    /// <returns>命中返回 true</returns>
    private static bool Matches(string entry, IPAddress candidate)
    {
        var separator = entry.IndexOf('/');

        // 不带斜杠：按单个 IP 精确比较
        if (separator < 0)
        {
            return IPAddress.TryParse(entry, out var single) && Normalize(single).Equals(candidate);
        }

        var addressPart = entry[..separator];
        var prefixPart = entry[(separator + 1)..];

        if (!IPAddress.TryParse(addressPart, out var networkAddress)) return false;
        if (!int.TryParse(prefixPart, out var prefixLength)) return false;

        var network = Normalize(networkAddress);
        var family = network.AddressFamily;

        // 前缀长度越界说明配置写错了，跳过该条，不放行
        var maxPrefix = family == AddressFamily.InterNetwork ? 32 : 128;
        if (prefixLength < 0 || prefixLength > maxPrefix) return false;

        // 同族才能比较，跨族直接不匹配
        if (candidate.AddressFamily != family) return false;

        var addressBytes = network.GetAddressBytes();
        var candidateBytes = candidate.GetAddressBytes();

        var fullBytes = prefixLength / 8;
        var remainingBits = prefixLength % 8;

        for (var i = 0; i < fullBytes; i++)
        {
            if (addressBytes[i] != candidateBytes[i]) return false;
        }

        if (remainingBits == 0) return true;

        // 末尾不完整的那一个字节按位比较
        var mask = (byte)(0xFF << (8 - remainingBits));
        return (addressBytes[fullBytes] & mask) == (candidateBytes[fullBytes] & mask);
    }

    /// <summary>
    ///     把 IPv4 映射到 IPv6 的写法还原成 IPv4，避免同族判断出错
    /// </summary>
    /// <param name="address">原始地址</param>
    /// <returns>归一化后的地址</returns>
    private static IPAddress Normalize(IPAddress address)
    {
        return address.IsIPv4MappedToIPv6 ? address.MapToIPv4() : address;
    }
}
