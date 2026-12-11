using SqlSugar;

namespace BrainrotApi.Core.Data.Entity.Gateway;

/// <summary>
/// 渠道密钥表：一个渠道可以有多把 key，每把单独记状态、余额与禁用原因
/// </summary>
[SugarTable("gateway_channel_keys")]
public record ChannelKeyEntity
{
    /// <summary>
    /// 主键
    /// </summary>
    [SugarColumn(ColumnName = "id", IsPrimaryKey = true, IsIdentity = true)]
    public long Id { get; init; }

    /// <summary>
    /// 所属渠道
    /// </summary>
    [SugarColumn(ColumnName = "channel_id", IsNullable = false)]
    public int ChannelId { get; init; }

    /// <summary>
    /// 上游密钥明文
    /// </summary>
    [SugarColumn(ColumnName = "key", ColumnDataType = "text", IsNullable = false)]
    public string Key { get; init; } = string.Empty;

    /// <summary>
    /// 密钥状态：1 启用、2 手动禁用、3 自动禁用、4 已失效
    /// </summary>
    [SugarColumn(ColumnName = "status", IsNullable = false)]
    public int Status { get; init; }

    /// <summary>
    /// 禁用原因
    /// </summary>
    [SugarColumn(ColumnName = "disabled_reason", Length = 255, IsNullable = false)]
    public string DisabledReason { get; init; } = string.Empty;

    /// <summary>
    /// 禁用时间，Unix 秒
    /// </summary>
    [SugarColumn(ColumnName = "disabled_at", IsNullable = false)]
    public long DisabledAt { get; init; }

    /// <summary>
    /// 该 key 的余额，多 key 模式下逐把记账
    /// </summary>
    [SugarColumn(ColumnName = "balance", IsNullable = false)]
    public long Balance { get; init; }

    /// <summary>
    /// 余额最后更新时间，Unix 秒
    /// </summary>
    [SugarColumn(ColumnName = "balance_updated_at", IsNullable = false)]
    public long BalanceUpdatedAt { get; init; }

    /// <summary>
    /// 创建时间，Unix 秒
    /// </summary>
    [SugarColumn(ColumnName = "created_at", IsNullable = false)]
    public long CreatedAt { get; init; }

    /// <summary>
    /// 更新时间，Unix 秒
    /// </summary>
    [SugarColumn(ColumnName = "updated_at", IsNullable = false)]
    public long UpdatedAt { get; init; }

    /// <summary>
    /// 软删时间，非空表示该密钥已删除
    /// </summary>
    [SugarColumn(ColumnName = "deleted_at", IsNullable = true)]
    public DateTime? DeletedAt { get; init; }
}
