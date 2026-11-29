using SqlSugar;

namespace BrainrotApi.Core.Data.Entity.Gateway;

/// <summary>
///     兑换码表，存可用于给钱包充值额度的兑换码，含面额、可用状态与有效期
/// </summary>
/// <remarks>
///     对应 new-api: model/redemption.go 的 <c>Redemption</c>。表名取自
///     model/table_names.go 的 <c>TableGatewayRedemptions</c>。
///     Go 的 <c>Count</c> 字段标了 <c>gorm:"-:all"</c>，只是请求体临时字段，不落库，因此不映射。
/// </remarks>
[SugarTable("gateway_redemptions")]
public class RedemptionEntity
{
    /// <summary>
    ///     主键
    /// </summary>
    [SugarColumn(ColumnName = "id", IsPrimaryKey = true, IsIdentity = true)]
    public int Id { get; init; }

    /// <summary>
    ///     兑换码生成者的用户 id，0 表示系统生成、不属于任何用户
    /// </summary>
    [SugarColumn(ColumnName = "user_id", IsNullable = false)]
    public int UserId { get; init; }

    /// <summary>
    ///     兑换码明文，全局唯一，用户凭它充值
    /// </summary>
    [SugarColumn(ColumnName = "key", Length = 32, IsNullable = false)]
    public string Key { get; init; } = string.Empty;

    /// <summary>
    ///     兑换码状态：1 可用、2 已禁用、3 已使用
    /// </summary>
    [SugarColumn(ColumnName = "status", IsNullable = false)]
    public int Status { get; init; }

    /// <summary>
    ///     兑换码名称，供管理端检索识别
    /// </summary>
    [SugarColumn(ColumnName = "name", IsNullable = false)]
    public string Name { get; init; } = string.Empty;

    /// <summary>
    ///     兑换成功后一次性加到钱包的额度
    /// </summary>
    [SugarColumn(ColumnName = "quota", IsNullable = false)]
    public int Quota { get; init; }

    /// <summary>
    ///     创建时间，Unix 秒
    /// </summary>
    [SugarColumn(ColumnName = "created_time", IsNullable = false)]
    public long CreatedTime { get; init; }

    /// <summary>
    ///     核销时间，Unix 秒；未核销为 0
    /// </summary>
    [SugarColumn(ColumnName = "redeemed_time", IsNullable = false)]
    public long RedeemedTime { get; init; }

    /// <summary>
    ///     核销该兑换码的用户 id，未核销为 0
    /// </summary>
    [SugarColumn(ColumnName = "used_user_id", IsNullable = false)]
    public int UsedUserId { get; init; }

    /// <summary>
    ///     软删时间，非空表示该行已被删除
    /// </summary>
    [SugarColumn(ColumnName = "deleted_at", IsNullable = true)]
    public DateTime? DeletedAt { get; init; }

    /// <summary>
    ///     过期时间，Unix 秒；0 表示永不过期
    /// </summary>
    [SugarColumn(ColumnName = "expired_time", IsNullable = false)]
    public long ExpiredTime { get; init; }
}
