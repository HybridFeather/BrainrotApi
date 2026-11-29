using System.Text.Json.Nodes;
using SqlSugar;

namespace BrainrotApi.Core.Data.Entity.Gateway;

/// <summary>
///     预填组表，保存前端下拉框可复用的条目集合，例如模型组、标签组、端点组
/// </summary>
/// <remarks>
///     对应 new-api: model/prefill_group.go 的 <c>PrefillGroup</c>。
///     <c>Items</c> 在 Go 里是自定义 JSON 类型 <c>JSONValue</c>，这里按 JSON 文本映射。
/// </remarks>
[SugarTable("gateway_prefill_groups")]
public record PrefillGroupEntity
{
    /// <summary>
    ///     主键
    /// </summary>
    [SugarColumn(ColumnName = "id", IsPrimaryKey = true, IsIdentity = true)]
    public int Id { get; init; }

    /// <summary>
    ///     组名，在未删除的记录中唯一，用于前端下拉框展示
    /// </summary>
    [SugarColumn(ColumnName = "name", Length = 64, IsNullable = false)]
    public string Name { get; init; } = string.Empty;

    /// <summary>
    ///     组类别，用于区分条目含义，例如 model、tag、endpoint
    /// </summary>
    [SugarColumn(ColumnName = "type", Length = 32, IsNullable = false)]
    public string Type { get; init; } = string.Empty;

    /// <summary>
    ///     组内条目，JSON 数组文本，例如 <c>["gpt-4o","gpt-3.5-turbo"]</c>
    /// </summary>
    [SugarColumn(ColumnName = "items", ColumnDataType = "json", IsJson = true, IsNullable = true)]
    public JsonArray Items { get; init; } = [];

    /// <summary>
    ///     组描述
    /// </summary>
    [SugarColumn(ColumnName = "description", Length = 255, IsNullable = true)]
    public string Description { get; init; } = string.Empty;

    /// <summary>
    ///     创建时间，Unix 秒
    /// </summary>
    [SugarColumn(ColumnName = "created_time", IsNullable = true)]
    public long CreatedTime { get; init; }

    /// <summary>
    ///     更新时间，Unix 秒，列表按此倒序展示
    /// </summary>
    [SugarColumn(ColumnName = "updated_time", IsNullable = true)]
    public long UpdatedTime { get; init; }

    /// <summary>
    ///     软删时间，非空表示该记录已删除
    /// </summary>
    [SugarColumn(ColumnName = "deleted_at", IsNullable = true)]
    public DateTime? DeletedAt { get; init; }
}