using SqlSugar;

namespace BrainrotApi.Core.Data.Entity.Gateway;

/// <summary>
///     任务插件版本表，每个插件每个版本占一行，存插件源码、图标与启用状态
/// </summary>
/// <remarks>
///     对应 new-api: model/task_plugin.go 的 <c>TaskPlugin</c>。源码与图标的 Go 类型 <c>LongText</c>
///     会按数据库方言落成 longtext／text，本项目只接 PostgreSQL，因此都按 text 映射。
/// </remarks>
[SugarTable("gateway_task_plugins")]
public class TaskPluginEntity
{
    /// <summary>
    ///     主键
    /// </summary>
    [SugarColumn(ColumnName = "id", IsPrimaryKey = true, IsIdentity = true)]
    public long Id { get; init; }

    /// <summary>
    ///     插件标识，与版本号一起唯一确定一个插件版本
    /// </summary>
    [SugarColumn(ColumnName = "key", Length = 128, IsNullable = false)]
    public string Key { get; init; } = string.Empty;

    /// <summary>
    ///     插件所依赖的宿主插件 API 版本
    /// </summary>
    [SugarColumn(ColumnName = "api_version", IsNullable = false)]
    public int ApiVersion { get; init; }

    /// <summary>
    ///     插件自身的版本号
    /// </summary>
    [SugarColumn(ColumnName = "version", Length = 64, IsNullable = false)]
    public string Version { get; init; } = string.Empty;

    /// <summary>
    ///     插件 JavaScript 源码
    /// </summary>
    [SugarColumn(ColumnName = "source", ColumnDataType = "text", IsNullable = false)]
    public string Source { get; init; } = string.Empty;

    /// <summary>
    ///     源码哈希，节点同步时用它判断该版本源码是否变化
    /// </summary>
    [SugarColumn(ColumnName = "source_hash", Length = 64, IsNullable = false)]
    public string SourceHash { get; init; } = string.Empty;

    /// <summary>
    ///     插件图标，以 data URI 存放；只通过图标接口单独下发，不进列表与详情响应
    /// </summary>
    [SugarColumn(ColumnName = "icon", ColumnDataType = "text", IsNullable = false)]
    public string Icon { get; init; } = string.Empty;

    /// <summary>
    ///     该版本是否启用
    /// </summary>
    [SugarColumn(ColumnName = "enabled", IsNullable = false)]
    public bool Enabled { get; init; }

    /// <summary>
    ///     是否为该插件当前生效的版本，同一插件标识下只有一行为真
    /// </summary>
    [SugarColumn(ColumnName = "active", IsNullable = false)]
    public bool Active { get; init; }

    /// <summary>
    ///     该版本落库时间，Unix 秒
    /// </summary>
    [SugarColumn(ColumnName = "created_at", IsNullable = false)]
    public long CreatedAt { get; init; }

    /// <summary>
    ///     备注
    /// </summary>
    [SugarColumn(ColumnName = "remark", ColumnDataType = "text", IsNullable = false)]
    public string Remark { get; init; } = string.Empty;
}
