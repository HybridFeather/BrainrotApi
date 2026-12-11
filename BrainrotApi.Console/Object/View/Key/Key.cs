using System.Text.Json.Serialization;
using BrainrotApi.Core.Constant;

namespace BrainrotApi.Console.Object.View.Key;

/// <summary>
/// 列表里的密钥，只带表格需要的字段
/// </summary>
public record ApiKey
{
    /// <summary>
    /// 主键
    /// </summary>
    [JsonPropertyName("id")]
    public int Id { get; init; }

    /// <summary>
    /// 名称
    /// </summary>
    [JsonPropertyName("name")]
    public string Name { get; init; } = string.Empty;

    /// <summary>
    /// key的末尾四位
    /// </summary>
    [JsonPropertyName("hint")]
    public string Hint { get; init; } = string.Empty;

    /// <summary>
    /// 状态
    /// </summary>
    [JsonPropertyName("status")]
    public TokenStatusEnum Status { get; init; }

    /// <summary>
    /// 分组名称
    /// </summary>
    [JsonPropertyName("group")]
    public string Group { get; init; } = string.Empty;

    /// <summary>
    /// 最后一次使用时间，Unix 秒
    /// </summary>
    [JsonPropertyName("accessed_time")]
    public long AccessedTime { get; init; }

    /// <summary>
    /// 过期时间，Unix 秒，-1 表示永不过期
    /// </summary>
    [JsonPropertyName("expired_time")]
    public long ExpiredTime { get; init; }

    /// <summary>
    /// 剩余额度
    /// </summary>
    [JsonPropertyName("remain_quota")]
    public long RemainQuota { get; init; }

    /// <summary>
    /// 已用额度
    /// </summary>
    [JsonPropertyName("used_quota")]
    public long UsedQuota { get; init; }

    /// <summary>
    /// 是否不限额度
    /// </summary>
    [JsonPropertyName("unlimited_quota")]
    public bool UnlimitedQuota { get; init; }
}

/// <summary>
/// 一条线路的对外地址
/// </summary>
public record ApiAddressItem
{
    /// <summary>
    /// 对外地址
    /// </summary>
    [JsonPropertyName("address")]
    public string Address { get; init; } = string.Empty;

    /// <summary>
    /// 线路说明，例如「美东线路」「日本线路」
    /// </summary>
    [JsonPropertyName("description")]
    public string Description { get; init; } = string.Empty;
}
