using SqlSugar;

namespace BrainrotApi.Core.Data.Entity.Gateway;

/// <summary>
/// 渠道分组表：把渠道按分组归拢，分组上挂消耗倍率
/// </summary>
[SugarTable("gateway_channel_groups")]
public record ChannelGroupEntity : BaseEntity
{
    /// <summary>
    /// 分组名，全局唯一
    /// </summary>
    [SugarColumn(ColumnName = "name", Length = 128, IsNullable = false)]
    public string Name { get; init; } = string.Empty;

    /// <summary>
    /// 是否启用，停用的分组不参与选渠道
    /// </summary>
    [SugarColumn(ColumnName = "enabled", IsNullable = false)]
    public bool Enabled { get; init; }

    /// <summary>
    /// 消耗倍率，浮点数且不允许负数；计费时与模型倍率相乘
    /// 1为正常倍率
    /// </summary>
    [SugarColumn(ColumnName = "price_ratio", IsNullable = false)]
    public double PriceRatio { get; init; } = 1;
}
