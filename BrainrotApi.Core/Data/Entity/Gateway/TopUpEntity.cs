using SqlSugar;

namespace BrainrotApi.Core.Data.Entity.Gateway;

/// <summary>
///     充值订单表，存用户通过第三方支付渠道在线充值的订单及其完成状态
/// </summary>
/// <remarks>
///     对应 new-api: model/topup.go 的 <c>TopUp</c>。表名取自
///     model/table_names.go 的 <c>TableGatewayTopUps</c>。
///     订阅订单完成时也会在该表落一条对应的充值记录。
/// </remarks>
[SugarTable("gateway_top_ups")]
public class TopUpEntity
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
    ///     本次充值换得的额度数量
    /// </summary>
    [SugarColumn(ColumnName = "amount", IsNullable = false)]
    public long Amount { get; init; }

    /// <summary>
    ///     实际支付金额，单位由所属支付渠道决定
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
    ///     处理该订单的支付网关，如 epay、stripe、creem，用于拦截跨网关回调
    /// </summary>
    [SugarColumn(ColumnName = "payment_provider", Length = 50, IsNullable = false)]
    public string PaymentProvider { get; init; } = string.Empty;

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
    ///     订单状态：pending 待支付、success 已到账、expired 已过期
    /// </summary>
    [SugarColumn(ColumnName = "status", IsNullable = false)]
    public string Status { get; init; } = string.Empty;
}
