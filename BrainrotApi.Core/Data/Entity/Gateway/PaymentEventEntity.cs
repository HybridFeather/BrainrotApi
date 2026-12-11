using SqlSugar;

namespace BrainrotApi.Core.Data.Entity.Gateway;

/// <summary>
/// 支付回调事件表：每个支付渠道的回调原样落一行，处理结果回写在同一行
/// </summary>
[SugarTable("gateway_payment_events")]
public record PaymentEventEntity
{
    /// <summary>
    /// 主键，UUID 文本
    /// </summary>
    [SugarColumn(ColumnName = "id", Length = 36, IsPrimaryKey = true)]
    public string Id { get; init; } = string.Empty;

    /// <summary>
    /// 支付渠道标识
    /// </summary>
    [SugarColumn(ColumnName = "provider", Length = 32, IsNullable = false)]
    public string Provider { get; init; } = string.Empty;

    /// <summary>
    /// 渠道侧的事件 id，用于去重
    /// </summary>
    [SugarColumn(ColumnName = "external_id", Length = 128, IsNullable = false)]
    public string ExternalId { get; init; } = string.Empty;

    /// <summary>
    /// 事件类型
    /// </summary>
    [SugarColumn(ColumnName = "event_type", Length = 48, IsNullable = false)]
    public string EventType { get; init; } = string.Empty;

    /// <summary>
    /// 渠道侧的商户订单号
    /// </summary>
    [SugarColumn(ColumnName = "trade_no", Length = 255, IsNullable = false)]
    public string TradeNo { get; init; } = string.Empty;

    /// <summary>
    /// 事件归属用户，0 表示没认出来
    /// </summary>
    [SugarColumn(ColumnName = "user_id", IsNullable = false)]
    public int UserId { get; init; }

    /// <summary>
    /// 折算成的额度
    /// </summary>
    [SugarColumn(ColumnName = "amount_quota", IsNullable = false)]
    public long AmountQuota { get; init; }

    /// <summary>
    /// 原始金额，按渠道给的字符串保存，避免精度丢失
    /// </summary>
    [SugarColumn(ColumnName = "money", Length = 32, IsNullable = false)]
    public string Money { get; init; } = string.Empty;

    /// <summary>
    /// 币种
    /// </summary>
    [SugarColumn(ColumnName = "currency", Length = 8, IsNullable = false)]
    public string Currency { get; init; } = string.Empty;

    /// <summary>
    /// 签名是否校验通过
    /// </summary>
    [SugarColumn(ColumnName = "signature_ok", IsNullable = false)]
    public bool SignatureOk { get; init; }

    /// <summary>
    /// 回调原文，JSON 文本
    /// </summary>
    [SugarColumn(ColumnName = "payload", ColumnDataType = "text", IsNullable = true)]
    public string Payload { get; init; } = string.Empty;

    /// <summary>
    /// 是否已处理
    /// </summary>
    [SugarColumn(ColumnName = "processed", IsNullable = false)]
    public bool Processed { get; init; }

    /// <summary>
    /// 处理失败的原因
    /// </summary>
    [SugarColumn(ColumnName = "process_error", Length = 255, IsNullable = false)]
    public string ProcessError { get; init; } = string.Empty;

    /// <summary>
    /// 收到时间，Unix 秒
    /// </summary>
    [SugarColumn(ColumnName = "received_at", IsNullable = false)]
    public long ReceivedAt { get; init; }
}
