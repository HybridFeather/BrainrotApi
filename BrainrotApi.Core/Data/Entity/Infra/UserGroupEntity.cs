using SqlSugar;

namespace BrainrotApi.Core.Data.Entity.Infra;

/// <summary>
/// 用户分组表：把用户按分组归拢，分组上挂折扣率与充值倍率
/// </summary>
[SugarTable("user_groups")]
public record UserGroupEntity : BaseEntity
{
    /// <summary>
    /// 分组名，全局唯一
    /// </summary>
    [SugarColumn(ColumnName = "name", Length = 128, IsNullable = false)]
    public string Name { get; init; } = string.Empty;

    /// <summary>
    /// 是否启用，停用的分组不能被授予也不能参与计费
    /// </summary>
    [SugarColumn(ColumnName = "enabled", IsNullable = false)]
    public bool Enabled { get; init; }

    /// <summary>
    /// 价格系数，1为正常价格
    /// </summary>
    [SugarColumn(ColumnName = "price_ratio", IsNullable = false)]
    public double PriceRatio { get; init; } = 1;

    /// <summary>
    /// 充值倍率，浮点数且不允许负数；充值到账额度按它放大
    /// </summary>
    [SugarColumn(ColumnName = "top_up_ratio", IsNullable = false)]
    public double TopUpRatio { get; init; } = 1;
}
