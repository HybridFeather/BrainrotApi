using System.Text.Json.Serialization;
using BrainrotApi.Console.Object.View.Subscription;
using BrainrotApi.Core.Object.DataTransfer;

namespace BrainrotApi.Console.Object.DataTransfer.Subscription;

/// <summary>
/// 我的订阅查询请求，暂不支持筛选
/// </summary>
public record SearchRequest : BaseSearchRequestBody;

/// <summary>
/// 我的订阅查询响应体
/// </summary>
public record SearchResponse : BaseSearchResponseBody
{
    /// <summary>
    /// 当前页的订阅，最新的在前
    /// </summary>
    [JsonPropertyName("list")]
    public List<SubscriptionItem> List { get; init; } = [];
}
