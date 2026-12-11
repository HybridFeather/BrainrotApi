using System.Text.Json.Serialization;

namespace BrainrotApi.Console.Object.View.Subscription;

/// <summary>
/// 表格里的一条订阅，只带展示需要的字段
/// </summary>
public record SubscriptionItem
{
    /// <summary>
    /// 订阅主键
    /// </summary>
    [JsonPropertyName("id")]
    public int Id { get; init; }

    /// <summary>
    /// 套餐标题
    /// </summary>
    [JsonPropertyName("plan_title")]
    public string PlanTitle { get; init; } = string.Empty;

    /// <summary>
    /// 订阅状态：active 生效中、expired 已过期、cancelled 已取消
    /// </summary>
    [JsonPropertyName("status")]
    public string Status { get; init; } = string.Empty;

    /// <summary>
    /// 本期可用额度总量，0 表示不限
    /// </summary>
    [JsonPropertyName("amount_total")]
    public long AmountTotal { get; init; }

    /// <summary>
    /// 本期已消耗额度
    /// </summary>
    [JsonPropertyName("amount_used")]
    public long AmountUsed { get; init; }

    /// <summary>
    /// 生效时间，Unix 秒
    /// </summary>
    [JsonPropertyName("start_time")]
    public long StartTime { get; init; }

    /// <summary>
    /// 到期时间，Unix 秒
    /// </summary>
    [JsonPropertyName("end_time")]
    public long EndTime { get; init; }

    /// <summary>
    /// 订阅来源：order 支付下单、admin 管理员绑定、balance 余额购买
    /// </summary>
    [JsonPropertyName("source")]
    public string Source { get; init; } = string.Empty;

    /// <summary>
    /// 创建时间，Unix 秒
    /// </summary>
    [JsonPropertyName("created_at")]
    public long CreatedAt { get; init; }
}
