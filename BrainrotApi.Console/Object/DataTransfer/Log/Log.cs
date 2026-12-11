using System.Text.Json.Serialization;
using BrainrotApi.Console.Object.View.Log;
using BrainrotApi.Core.Object.DataTransfer;

namespace BrainrotApi.Console.Object.DataTransfer.Log;

/// <summary>
/// 使用记录查询请求
/// </summary>
public record SearchRequest : BaseSearchRequestBody
{
    /// <summary>
    /// 令牌名称，模糊匹配；空串表示不限
    /// </summary>
    [JsonPropertyName("token_name")]
    public string TokenName { get; init; } = string.Empty;

    /// <summary>
    /// 模型名称，精确匹配；空串表示不限
    /// </summary>
    [JsonPropertyName("model_name")]
    public string ModelName { get; init; } = string.Empty;

    /// <summary>
    /// 分组名称，精确匹配；空串表示不限
    /// </summary>
    [JsonPropertyName("group")]
    public string Group { get; init; } = string.Empty;

    /// <summary>
    /// 起始时间，Unix 秒；0 表示不限起点
    /// </summary>
    [JsonPropertyName("start_time")]
    public long StartTime { get; init; }

    /// <summary>
    /// 结束时间，Unix 秒；0 表示不限终点
    /// </summary>
    [JsonPropertyName("end_time")]
    public long EndTime { get; init; }
}

/// <summary>
/// 使用记录查询响应体
/// </summary>
public record SearchResponse : BaseSearchResponseBody
{
    /// <summary>
    /// 当前页的消费记录，最新的在前
    /// </summary>
    [JsonPropertyName("list")]
    public List<UsageLog> List { get; init; } = [];
}
