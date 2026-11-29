using SqlSugar;

namespace BrainrotApi.Core.Data.Entity.Gateway;

/// <summary>
///     订阅订单表，存用户购买订阅套餐的支付订单，订单完成时才生成对应的用户订阅
/// </summary>
/// <remarks>
///     对应 new-api: model/subscription.go 的 <c>SubscriptionOrder</c>。表名取自
///     model/table_names.go 的 <c>TableGatewaySubscriptionOrders</c>。
/// </remarks>
[SugarTable("gateway_subscription_orders")]
public class SubscriptionOrderEntity
{
    /// <summary>
    ///     主键
    /// </summary>
    [SugarColumn(ColumnName = "id", IsPrimaryKey = true, IsIdentity = true)]
    public int Id { get; init; }

    /// <summary>
    ///     下单用户 id
    /// </summary>
    [SugarColumn(ColumnName = "user_id", IsNullable = false)]
    public int UserId { get; init; }

    /// <summary>
    ///     购买的订阅套餐 id
    /// </summary>
    [SugarColumn(ColumnName = "plan_id", IsNullable = false)]
    public int PlanId { get; init; }

    /// <summary>
    ///     订单金额，下单时的套餐标价快照
    /// </summary>
    [SugarColumn(ColumnName = "money", IsNullable = false)]
    public double Money { get; init; }

    /// <summary>
    ///     支付渠道侧订单号，全局唯一，回调按它定位订单
    /// </summary>
    [SugarColumn(ColumnName = "trade_no", Length = 255, IsNullable = false)]
    public string TradeNo { get; init; } = string.Empty;

    /// <summary>
    ///     用户实际选择的支付方式，如 stripe、balance
    /// </summary>
    [SugarColumn(ColumnName = "payment_method", Length = 50, IsNullable = false)]
    public string PaymentMethod { get; init; } = string.Empty;

    /// <summary>
    ///     处理该订单的支付网关，用于拦截跨网关回调
    /// </summary>
    [SugarColumn(ColumnName = "payment_provider", Length = 50, IsNullable = false)]
    public string PaymentProvider { get; init; } = string.Empty;

    /// <summary>
    ///     订单状态：pending 待支付、success 已完成、expired 已过期
    /// </summary>
    [SugarColumn(ColumnName = "status", IsNullable = false)]
    public string Status { get; init; } = string.Empty;

    /// <summary>
    ///     下单时间，Unix 秒
    /// </summary>
    [SugarColumn(ColumnName = "create_time", IsNullable = false)]
    public long CreateTime { get; init; }

    /// <summary>
    ///     订单完成时间，Unix 秒；未完成为 0
    /// </summary>
    [SugarColumn(ColumnName = "complete_time", IsNullable = false)]
    public long CompleteTime { get; init; }

    /// <summary>
    ///     支付网关回调的原始载荷，留档备查
    /// </summary>
    [SugarColumn(ColumnName = "provider_payload", ColumnDataType = "text", IsNullable = true)]
    public string ProviderPayload { get; init; } = string.Empty;
}
