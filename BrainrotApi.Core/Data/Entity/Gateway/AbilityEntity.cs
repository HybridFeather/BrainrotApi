using SqlSugar;

namespace BrainrotApi.Core.Data.Entity.Gateway;

/// <summary>
///     渠道能力表，记录"某个分组的某个模型可以由哪些渠道提供"
/// </summary>
/// <remarks>
///     对应 new-api: model/ability.go 的 <c>Ability</c>。
///     由渠道的模型清单与分组展开而来，路由选渠道时以本表为准。
/// </remarks>
[SugarTable("gateway_abilities")]
public record AbilityEntity
{
    /// <summary>
    ///     用户分组名，与模型名、渠道 id 一起构成联合主键
    /// </summary>
    [SugarColumn(ColumnName = "group", Length = 64, IsPrimaryKey = true, IsNullable = false)]
    public string Group { get; init; } = string.Empty;

    /// <summary>
    ///     模型名，与分组名、渠道 id 一起构成联合主键
    /// </summary>
    [SugarColumn(ColumnName = "model", Length = 255, IsPrimaryKey = true, IsNullable = false)]
    public string Model { get; init; } = string.Empty;

    /// <summary>
    ///     渠道 id，与分组名、模型名一起构成联合主键
    /// </summary>
    [SugarColumn(ColumnName = "channel_id", IsPrimaryKey = true, IsNullable = false)]
    public int ChannelId { get; init; }

    /// <summary>
    ///     该渠道当前是否能为该分组提供该模型；渠道被禁用时同步置为 false
    /// </summary>
    [SugarColumn(ColumnName = "enabled", IsNullable = true)]
    public bool Enabled { get; init; }

    /// <summary>
    ///     路由优先级，同一分组同一模型下按优先级从高到低挑选渠道
    /// </summary>
    [SugarColumn(ColumnName = "priority", IsNullable = true)]
    public long Priority { get; init; }

    /// <summary>
    ///     负载均衡权重，同一优先级内按权重加权随机
    /// </summary>
    [SugarColumn(ColumnName = "weight", IsNullable = true)]
    public int Weight { get; init; }

    /// <summary>
    ///     渠道标签快照，供按标签批量启停能力
    /// </summary>
    [SugarColumn(ColumnName = "tag", IsNullable = true)]
    public string Tag { get; init; } = string.Empty;
}