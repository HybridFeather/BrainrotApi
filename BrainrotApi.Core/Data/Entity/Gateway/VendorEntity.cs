using SqlSugar;

namespace BrainrotApi.Core.Data.Entity.Gateway;

/// <summary>
///     供应商表，保存模型所属的上游厂商信息
/// </summary>
/// <remarks>
///     对应 new-api: model/vendor_meta.go 的 <c>Vendor</c>。
///     Go 里标了 <c>gorm:"-"</c> 的 <c>ModelCount</c> 与 <c>Version</c> 是查询时填充的展示字段，
///     不是表列，未映射。
/// </remarks>
[SugarTable("gateway_vendors")]
public class VendorEntity
{
    /// <summary>
    ///     主键
    /// </summary>
    [SugarColumn(ColumnName = "id", IsPrimaryKey = true, IsIdentity = true)]
    public int Id { get; init; }

    /// <summary>
    ///     供应商名称，与软删时间共同保证未删除的记录不重名
    /// </summary>
    [SugarColumn(ColumnName = "name", Length = 128, IsNullable = false)]
    public string Name { get; init; } = string.Empty;

    /// <summary>
    ///     供应商描述
    /// </summary>
    [SugarColumn(ColumnName = "description", ColumnDataType = "text", IsNullable = false)]
    public string Description { get; init; } = string.Empty;

    /// <summary>
    ///     图标名，取 <c>@lobehub/icons</c> 的图标标识，前端可直接渲染
    /// </summary>
    [SugarColumn(ColumnName = "icon", Length = 128, IsNullable = false)]
    public string Icon { get; init; } = string.Empty;

    /// <summary>
    ///     状态：1 启用
    /// </summary>
    [SugarColumn(ColumnName = "status", IsNullable = false)]
    public int Status { get; init; }

    /// <summary>
    ///     创建时间，Unix 秒
    /// </summary>
    [SugarColumn(ColumnName = "created_time", IsNullable = false)]
    public long CreatedTime { get; init; }

    /// <summary>
    ///     更新时间，Unix 秒
    /// </summary>
    [SugarColumn(ColumnName = "updated_time", IsNullable = false)]
    public long UpdatedTime { get; init; }

    /// <summary>
    ///     软删时间，非空表示该记录已删除
    /// </summary>
    [SugarColumn(ColumnName = "deleted_at", IsNullable = true)]
    public DateTime? DeletedAt { get; init; }
}
