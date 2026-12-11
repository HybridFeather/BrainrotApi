using SqlSugar;

namespace BrainrotApi.Core.Data.Entity.Gateway;

/// <summary>
/// 渠道与模型的对应关系表：一行表示某个渠道能提供某个模型
/// </summary>
/// <remarks>
/// 一个渠道可以挂多个模型，因此是多行；同一对组合不允许重复。
/// 取代 <c>channels.models</c> 那列逗号清单，后者已弃用。
/// </remarks>
[SugarTable("gateway_channel_models")]
public record ChannelModelEntity : BaseEntity
{
    /// <summary>
    /// 渠道 id，指向 <c>channels</c>
    /// </summary>
    [SugarColumn(ColumnName = "channel_id", IsNullable = false)]
    public int ChannelId { get; init; }

    /// <summary>
    /// 模型名，指向 <c>models.model_name</c>
    /// </summary>
    [SugarColumn(ColumnName = "model_name", Length = 255, IsNullable = false)]
    public string ModelName { get; init; } = string.Empty;
}
