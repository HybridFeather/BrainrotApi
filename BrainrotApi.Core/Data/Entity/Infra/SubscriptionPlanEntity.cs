using SqlSugar;

namespace BrainrotApi.Core.Data.Entity.Infra;

/// <summary>
///     订阅套餐表，定义可售卖的订阅计划的价格、时长、额度总量与额度重置规则
/// </summary>
/// <remarks>
///     对应 new-api: model/subscription.go 的 <c>SubscriptionPlan</c>。该结构体没有
///     <c>TableName()</c> 方法，表名按 GORM 默认蛇形复数命名，即 <c>subscription_plans</c>。
/// </remarks>
[SugarTable("subscription_plans")]
public class SubscriptionPlanEntity
{
    /// <summary>
    ///     主键
    /// </summary>
    [SugarColumn(ColumnName = "id", IsPrimaryKey = true, IsIdentity = true)]
    public int Id { get; init; }

    /// <summary>
    ///     套餐标题，展示给用户
    /// </summary>
    [SugarColumn(ColumnName = "title", Length = 128, IsNullable = false)]
    public string Title { get; init; } = string.Empty;

    /// <summary>
    ///     套餐副标题，用于补充说明卖点
    /// </summary>
    [SugarColumn(ColumnName = "subtitle", Length = 255, IsNullable = true)]
    public string Subtitle { get; init; } = string.Empty;

    /// <summary>
    ///     标价金额，小数部分最多六位
    /// </summary>
    [SugarColumn(ColumnName = "price_amount", IsNullable = false)]
    public double PriceAmount { get; init; }

    /// <summary>
    ///     标价货币代码，如 USD
    /// </summary>
    [SugarColumn(ColumnName = "currency", Length = 8, IsNullable = false)]
    public string Currency { get; init; } = string.Empty;

    /// <summary>
    ///     时长单位：year、month、day、hour、custom
    /// </summary>
    [SugarColumn(ColumnName = "duration_unit", Length = 16, IsNullable = false)]
    public string DurationUnit { get; init; } = string.Empty;

    /// <summary>
    ///     时长数量，与 <see cref="DurationUnit" /> 组合成订阅有效期
    /// </summary>
    [SugarColumn(ColumnName = "duration_value", IsNullable = false)]
    public int DurationValue { get; init; }

    /// <summary>
    ///     自定义有效期的秒数，仅当时长单位为 custom 时使用
    /// </summary>
    [SugarColumn(ColumnName = "custom_seconds", IsNullable = false)]
    public long CustomSeconds { get; init; }

    /// <summary>
    ///     套餐是否上架可售
    /// </summary>
    [SugarColumn(ColumnName = "enabled", IsNullable = false)]
    public bool Enabled { get; init; }

    /// <summary>
    ///     套餐列表排序值，越小越靠前
    /// </summary>
    [SugarColumn(ColumnName = "sort_order", IsNullable = false)]
    public int SortOrder { get; init; }

    /// <summary>
    ///     是否允许用钱包余额购买，为空时按允许处理
    /// </summary>
    [SugarColumn(ColumnName = "allow_balance_pay", IsNullable = true)]
    public bool? AllowBalancePay { get; init; }

    /// <summary>
    ///     订阅额度用尽后是否允许回落到钱包余额，为空时按允许处理
    /// </summary>
    [SugarColumn(ColumnName = "allow_wallet_overflow", IsNullable = true)]
    public bool? AllowWalletOverflow { get; init; }

    /// <summary>
    ///     Stripe 侧价格 id，创建 Stripe 结账会话时使用
    /// </summary>
    [SugarColumn(ColumnName = "stripe_price_id", Length = 128, IsNullable = true)]
    public string StripePriceId { get; init; } = string.Empty;

    /// <summary>
    ///     Creem 侧商品 id
    /// </summary>
    [SugarColumn(ColumnName = "creem_product_id", Length = 128, IsNullable = true)]
    public string CreemProductId { get; init; } = string.Empty;

    /// <summary>
    ///     Waffo Pancake 侧商品 id
    /// </summary>
    [SugarColumn(ColumnName = "waffo_pancake_product_id", Length = 128, IsNullable = true)]
    public string WaffoPancakeProductId { get; init; } = string.Empty;

    /// <summary>
    ///     单个用户可购买该套餐的次数上限，0 表示不限
    /// </summary>
    [SugarColumn(ColumnName = "max_purchase_per_user", IsNullable = false)]
    public int MaxPurchasePerUser { get; init; }

    /// <summary>
    ///     购买后升级到的用户分组，空表示不调整分组
    /// </summary>
    [SugarColumn(ColumnName = "upgrade_group", Length = 64, IsNullable = true)]
    public string UpgradeGroup { get; init; } = string.Empty;

    /// <summary>
    ///     订阅到期后降级到的用户分组，空表示回退到购买前的分组
    /// </summary>
    [SugarColumn(ColumnName = "downgrade_group", Length = 64, IsNullable = true)]
    public string DowngradeGroup { get; init; } = string.Empty;

    /// <summary>
    ///     订阅期内可用的额度总量，0 表示不限
    /// </summary>
    [SugarColumn(ColumnName = "total_amount", IsNullable = false)]
    public long TotalAmount { get; init; }

    /// <summary>
    ///     额度重置周期：never、daily、weekly、monthly、custom
    /// </summary>
    [SugarColumn(ColumnName = "quota_reset_period", Length = 16, IsNullable = true)]
    public string QuotaResetPeriod { get; init; } = string.Empty;

    /// <summary>
    ///     自定义额度重置周期的秒数，仅当重置周期为 custom 时使用
    /// </summary>
    [SugarColumn(ColumnName = "quota_reset_custom_seconds", IsNullable = true)]
    public long QuotaResetCustomSeconds { get; init; }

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
