using SqlSugar;

namespace BrainrotApi.Core.Data.Entity.Gateway;

/// <summary>
/// 渠道能力表，记录"某个分组的某个模型可以由哪些渠道提供"
/// </summary>
/// <remarks>
/// 已过时。模型与渠道的对应关系改由渠道分组 + 渠道自身的模型清单表达，
/// 新代码不要再读写这张表；保留实体只为兼容存量数据与既有查询。
/// </remarks>
[SugarTable("gateway_abilities")]
[Obsolete("gateway_abilities 已废弃，模型可用性请走渠道分组与渠道模型清单，不要在新代码中使用本实体")]
public record AbilityEntity
{
    /// <summary>
    /// 用户分组名，与模型名、渠道 id 一起构成联合主键
    /// </summary>
    [SugarColumn(ColumnName = "group", Length = 64, IsPrimaryKey = true, IsNullable = false)]
    public string Group { get; init; } = string.Empty;

    /// <summary>
    /// 模型名，与分组名、渠道 id 一起构成联合主键
    /// </summary>
    [SugarColumn(ColumnName = "model", Length = 255, IsPrimaryKey = true, IsNullable = false)]
    public string Model { get; init; } = string.Empty;

    /// <summary>
    /// 渠道 id，与分组名、模型名一起构成联合主键
    /// </summary>
    [SugarColumn(ColumnName = "channel_id", IsPrimaryKey = true, IsNullable = false)]
    public int ChannelId { get; init; }

    /// <summary>
    /// 该渠道当前是否能为该分组提供该模型；渠道被禁用时同步置为 false
    /// </summary>
    [SugarColumn(ColumnName = "enabled", IsNullable = true)]
    public bool Enabled { get; init; }

    /// <summary>
    /// 路由优先级，同一分组同一模型下按优先级从高到低挑选渠道
    /// </summary>
    [SugarColumn(ColumnName = "priority", IsNullable = true)]
    public long Priority { get; init; }

    /// <summary>
    /// 负载均衡权重，同一优先级内按权重加权随机
    /// </summary>
    [SugarColumn(ColumnName = "weight", IsNullable = true)]
    public int Weight { get; init; }

    /// <summary>
    /// 渠道标签快照，供按标签批量启停能力
    /// </summary>
    [SugarColumn(ColumnName = "tag", IsNullable = true)]
    public string Tag { get; init; } = string.Empty;
}