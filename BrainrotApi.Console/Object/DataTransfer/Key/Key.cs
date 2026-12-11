using System.Text.Json.Serialization;
using BrainrotApi.Console.Object.View.Key;
using BrainrotApi.Core.Constant;
using BrainrotApi.Core.Object.DataTransfer;

namespace BrainrotApi.Console.Object.DataTransfer.Key;

/// <summary>
/// 查询请求
/// </summary>
public record SearchRequest : BaseSearchRequestBody
{
    /// <summary>
    /// key名称
    /// </summary>
    [JsonPropertyName("name")]
    public string Name { get; init; } = string.Empty;

    /// <summary>
    /// 状态
    /// 为空则查询全部
    /// </summary>
    [JsonPropertyName("status")]
    public TokenStatusEnum? Status { get; init; }

    /// <summary>
    /// key分组
    /// 分组id
    /// </summary>
    [JsonPropertyName("group")]
    public string Group { get; init; } = string.Empty;

    /// <summary>
    /// 额度状态：exhausted 表示已耗尽，available 表示未耗尽
    /// 为空则查询全部
    /// </summary>
    [JsonPropertyName("quota_state")]
    public string QuotaState { get; init; } = string.Empty;
}

/// <summary>
/// 查询响应体
/// </summary>
public record SearchResponse : BaseSearchResponseBody
{
    /// <summary>
    /// 用户的key
    /// </summary>
    [JsonPropertyName("list")]
    public List<ApiKey> List { get; init; } = [];
}

/// <summary>
/// 详情请求
/// </summary>
public record InfoRequest
{
    /// <summary>
    /// 密钥主键
    /// </summary>
    [JsonPropertyName("id")]
    public int Id { get; init; }
}

/// <summary>
/// 详情响应体，只带编辑弹窗回填需要的字段
/// </summary>
public record InfoResponse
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
    /// 分组名称
    /// </summary>
    [JsonPropertyName("group")]
    public string Group { get; init; } = string.Empty;

    /// <summary>
    /// 过期时间，Unix 秒，-1 表示永不过期
    /// </summary>
    [JsonPropertyName("expired_time")]
    public long ExpiredTime { get; init; }

    /// <summary>
    /// 允许的模型名列表，空数组表示不限制
    /// </summary>
    [JsonPropertyName("model_limits")]
    public List<string> ModelLimits { get; init; } = [];

    /// <summary>
    /// IP 白名单，空数组表示不限制
    /// </summary>
    [JsonPropertyName("allow_ips")]
    public List<string> AllowIps { get; init; } = [];
}

/// <summary>
/// 新建密钥请求
/// </summary>
public record AddRequest
{
    /// <summary>
    /// 密钥名称
    /// </summary>
    [JsonPropertyName("name")]
    public string Name { get; init; } = string.Empty;

    /// <summary>
    /// 额度上限；unlimited_quota 为 true 时忽略
    /// </summary>
    [JsonPropertyName("remain_quota")]
    public int RemainQuota { get; init; }

    /// <summary>
    /// 是否不限额度
    /// </summary>
    [JsonPropertyName("unlimited_quota")]
    public bool UnlimitedQuota { get; init; }

    /// <summary>
    /// 过期时刻，Unix 秒，-1 表示永不过期
    /// </summary>
    [JsonPropertyName("expired_time")]
    public long ExpiredTime { get; init; }

    /// <summary>
    /// 允许使用的分组，为空时跟随用户默认分组
    /// </summary>
    [JsonPropertyName("group")]
    public string Group { get; init; } = string.Empty;

    /// <summary>
    /// 允许的模型名列表，空数组表示不限制
    /// </summary>
    [JsonPropertyName("model_limits")]
    public List<string> ModelLimits { get; init; } = [];

    /// <summary>
    /// IP 白名单，支持单个 IP 与 CIDR，空数组表示不限制
    /// </summary>
    [JsonPropertyName("allow_ips")]
    public List<string> AllowIps { get; init; } = [];
}

/// <summary>
/// 新建密钥响应体
/// </summary>
public record AddResponse
{
    /// <summary>
    /// 密钥明文，只在这里返回一次
    /// </summary>
    [JsonPropertyName("key")]
    public string Key { get; init; } = string.Empty;
}

/// <summary>
/// 修改密钥请求
/// </summary>
public record ModifyRequest
{
    /// <summary>
    /// 密钥主键
    /// </summary>
    [JsonPropertyName("id")]
    public int Id { get; init; }

    /// <summary>
    /// 密钥名称
    /// </summary>
    [JsonPropertyName("name")]
    public string Name { get; init; } = string.Empty;

    /// <summary>
    /// 过期时刻，Unix 秒，-1 表示永不过期
    /// </summary>
    [JsonPropertyName("expired_time")]
    public long ExpiredTime { get; init; }

    /// <summary>
    /// 允许使用的分组，为空则不修改
    /// </summary>
    [JsonPropertyName("group")]
    public string Group { get; init; } = string.Empty;

    /// <summary>
    /// 允许的模型名列表，空数组表示不限制
    /// </summary>
    [JsonPropertyName("model_limits")]
    public List<string> ModelLimits { get; init; } = [];

    /// <summary>
    /// IP 白名单，支持单个 IP 与 CIDR，空数组表示不限制
    /// </summary>
    [JsonPropertyName("allow_ips")]
    public List<string> AllowIps { get; init; } = [];
}

/// <summary>
/// 切换启用状态请求
/// </summary>
public record StatusRequest
{
    /// <summary>
    /// 密钥主键
    /// </summary>
    [JsonPropertyName("id")]
    public int Id { get; init; }

    /// <summary>
    /// 要改成什么状态
    /// </summary>
    [JsonPropertyName("status")]
    public TokenStatusEnum Status { get; init; }
}

/// <summary>
/// 删除密钥请求
/// </summary>
public record DeleteRequest
{
    /// <summary>
    /// 密钥主键
    /// </summary>
    [JsonPropertyName("id")]
    public int Id { get; init; }
}

/// <summary>
/// 调用网关所需的地址列表
/// </summary>
public record UrlsResponse
{
    /// <summary>
    /// 各条线路的对外地址，按创建时间升序
    /// </summary>
    [JsonPropertyName("list")]
    public List<ApiAddressItem> List { get; init; } = [];
}
