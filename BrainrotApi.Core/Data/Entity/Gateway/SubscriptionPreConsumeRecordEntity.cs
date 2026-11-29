using SqlSugar;

namespace BrainrotApi.Core.Data.Entity.Gateway;

/// <summary>
///     订阅预扣记录表，按请求 id 保存订阅额度的预扣与退款状态，保证同一请求重复扣减时只生效一次
/// </summary>
/// <remarks>
///     对应 new-api: model/subscription.go 的 <c>SubscriptionPreConsumeRecord</c>。表名取自
///     model/table_names.go 的 <c>TableGatewaySubscriptionPreConsumeRecords</c>。
/// </remarks>
[SugarTable("gateway_subscription_pre_consume_records")]
public class SubscriptionPreConsumeRecordEntity
{
    /// <summary>
    ///     主键
    /// </summary>
    [SugarColumn(ColumnName = "id", IsPrimaryKey = true, IsIdentity = true)]
    public int Id { get; init; }

    /// <summary>
    ///     请求 id，全局唯一，用于识别同一请求的重复预扣
    /// </summary>
    [SugarColumn(ColumnName = "request_id", Length = 64, IsNullable = false)]
    public string RequestId { get; init; } = string.Empty;

    /// <summary>
    ///     发起请求的用户 id
    /// </summary>
    [SugarColumn(ColumnName = "user_id", IsNullable = false)]
    public int UserId { get; init; }

    /// <summary>
    ///     本次预扣实际扣减的用户订阅 id
    /// </summary>
    [SugarColumn(ColumnName = "user_subscription_id", IsNullable = false)]
    public int UserSubscriptionId { get; init; }

    /// <summary>
    ///     预扣的额度数量
    /// </summary>
    [SugarColumn(ColumnName = "pre_consumed", IsNullable = false)]
    public long PreConsumed { get; init; }

    /// <summary>
    ///     记录状态：consumed 已扣减、refunded 已退款
    /// </summary>
    [SugarColumn(ColumnName = "status", Length = 32, IsNullable = false)]
    public string Status { get; init; } = string.Empty;

    /// <summary>
    ///     创建时间，Unix 秒
    /// </summary>
    [SugarColumn(ColumnName = "created_at", IsNullable = false)]
    public long CreatedAt { get; init; }

    /// <summary>
    ///     最后更新时间，Unix 秒；清理过期幂等记录时按它筛选
    /// </summary>
    [SugarColumn(ColumnName = "updated_at", IsNullable = false)]
    public long UpdatedAt { get; init; }
}
