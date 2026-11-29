using SqlSugar;

namespace BrainrotApi.Core.Data.Entity.Gateway;

/// <summary>
///     用户订阅实例表，记录用户已购订阅的额度总量、已用量、生效期与分组升降级快照
/// </summary>
/// <remarks>
///     对应 new-api: model/subscription.go 的 <c>UserSubscription</c>。表名取自
///     model/table_names.go 的 <c>TableGatewayUserSubscriptions</c>。
/// </remarks>
[SugarTable("gateway_user_subscriptions")]
public class UserSubscriptionEntity
{
    /// <summary>
    ///     主键
    /// </summary>
    [SugarColumn(ColumnName = "id", IsPrimaryKey = true, IsIdentity = true)]
    public int Id { get; init; }

    /// <summary>
    ///     订阅归属的用户 id
    /// </summary>
    [SugarColumn(ColumnName = "user_id", IsNullable = false)]
    public int UserId { get; init; }

    /// <summary>
    ///     来源订阅套餐 id
    /// </summary>
    [SugarColumn(ColumnName = "plan_id", IsNullable = false)]
    public int PlanId { get; init; }

    /// <summary>
    ///     本期可用额度总量，0 表示不限
    /// </summary>
    [SugarColumn(ColumnName = "amount_total", IsNullable = false)]
    public long AmountTotal { get; init; }

    /// <summary>
    ///     本期已消耗额度
    /// </summary>
    [SugarColumn(ColumnName = "amount_used", IsNullable = false)]
    public long AmountUsed { get; init; }

    /// <summary>
    ///     订阅生效时间，Unix 秒
    /// </summary>
    [SugarColumn(ColumnName = "start_time", IsNullable = false)]
    public long StartTime { get; init; }

    /// <summary>
    ///     订阅到期时间，Unix 秒
    /// </summary>
    [SugarColumn(ColumnName = "end_time", IsNullable = false)]
    public long EndTime { get; init; }

    /// <summary>
    ///     订阅状态：active 生效中、expired 已过期、cancelled 已取消
    /// </summary>
    [SugarColumn(ColumnName = "status", Length = 32, IsNullable = false)]
    public string Status { get; init; } = string.Empty;

    /// <summary>
    ///     订阅来源：order 支付下单、admin 管理员绑定、balance 余额购买
    /// </summary>
    [SugarColumn(ColumnName = "source", Length = 32, IsNullable = true)]
    public string Source { get; init; } = string.Empty;

    /// <summary>
    ///     最近一次额度重置时间，Unix 秒；0 表示从未重置
    /// </summary>
    [SugarColumn(ColumnName = "last_reset_time", IsNullable = false)]
    public long LastResetTime { get; init; }

    /// <summary>
    ///     下次额度重置时间，Unix 秒；0 表示不再重置
    /// </summary>
    [SugarColumn(ColumnName = "next_reset_time", IsNullable = false)]
    public long NextResetTime { get; init; }

    /// <summary>
    ///     购买时升级到的用户分组，空表示未调整分组
    /// </summary>
    [SugarColumn(ColumnName = "upgrade_group", Length = 64, IsNullable = true)]
    public string UpgradeGroup { get; init; } = string.Empty;

    /// <summary>
    ///     购买前的用户分组快照，到期时用于回退
    /// </summary>
    [SugarColumn(ColumnName = "prev_user_group", Length = 64, IsNullable = true)]
    public string PrevUserGroup { get; init; } = string.Empty;

    /// <summary>
    ///     到期时降级到的用户分组，取自套餐快照；空表示回退到购买前的分组
    /// </summary>
    [SugarColumn(ColumnName = "downgrade_group", Length = 64, IsNullable = true)]
    public string DowngradeGroup { get; init; } = string.Empty;

    /// <summary>
    ///     本订阅额度用尽后是否允许回落到钱包余额，取自套餐快照
    /// </summary>
    [SugarColumn(ColumnName = "allow_wallet_overflow", IsNullable = false)]
    public bool AllowWalletOverflow { get; init; }

    /// <summary>
    ///     创建时间，Unix 秒
    /// </summary>
    [SugarColumn(ColumnName = "created_at", IsNullable = false)]
    public long CreatedAt { get; init; }

    /// <summary>
    ///     最后更新时间，Unix 秒
    /// </summary>
    [SugarColumn(ColumnName = "updated_at", IsNullable = false)]
    public long UpdatedAt { get; init; }
}
