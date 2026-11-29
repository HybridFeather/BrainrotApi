using SqlSugar;

namespace BrainrotApi.Core.Data.Entity.Gateway;

/// <summary>
///     模型元数据表，保存模型的展示信息、所属供应商与名称匹配规则
/// </summary>
/// <remarks>
///     对应 new-api: model/model_meta.go 的 <c>Model</c>。
///     Go 里标了 <c>gorm:"-"</c> 的字段（<c>SupportedEndpoints</c>、<c>BoundChannels</c>、
///     <c>EnableGroups</c>、<c>QuotaTypes</c>、<c>MatchedModels</c>、<c>MatchedCount</c>、
///     <c>HasMetadata</c>、<c>ConfiguredChannelCount</c>、<c>SquareState</c>）是查询时填充的展示字段，
///     不是表列，未映射。
/// </remarks>
[SugarTable("gateway_models")]
public class ModelEntity
{
    /// <summary>
    ///     主键
    /// </summary>
    [SugarColumn(ColumnName = "id", IsPrimaryKey = true, IsIdentity = true)]
    public int Id { get; init; }

    /// <summary>
    ///     模型名，与软删时间共同保证未删除的记录不重名
    /// </summary>
    [SugarColumn(ColumnName = "model_name", Length = 128, IsNullable = false)]
    public string ModelName { get; init; } = string.Empty;

    /// <summary>
    ///     模型描述
    /// </summary>
    [SugarColumn(ColumnName = "description", ColumnDataType = "text", IsNullable = false)]
    public string Description { get; init; } = string.Empty;

    /// <summary>
    ///     图标名，前端据此渲染供应商图标
    /// </summary>
    [SugarColumn(ColumnName = "icon", Length = 128, IsNullable = false)]
    public string Icon { get; init; } = string.Empty;

    /// <summary>
    ///     标签，逗号分隔，用于模型筛选
    /// </summary>
    [SugarColumn(ColumnName = "tags", Length = 255, IsNullable = false)]
    public string Tags { get; init; } = string.Empty;

    /// <summary>
    ///     所属供应商 id，指向供应商表
    /// </summary>
    [SugarColumn(ColumnName = "vendor_id", IsNullable = false)]
    public int VendorId { get; init; }

    /// <summary>
    ///     模型支持的端点清单，JSON 文本
    /// </summary>
    [SugarColumn(ColumnName = "endpoints", ColumnDataType = "text", IsNullable = false)]
    public string Endpoints { get; init; } = string.Empty;

    /// <summary>
    ///     状态：1 启用、0 禁用，禁用后不在模型广场展示
    /// </summary>
    [SugarColumn(ColumnName = "status", IsNullable = false)]
    public int Status { get; init; }

    /// <summary>
    ///     是否跟随官方同步：1 是、0 否
    /// </summary>
    [SugarColumn(ColumnName = "sync_official", IsNullable = false)]
    public int SyncOfficial { get; init; }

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

    /// <summary>
    ///     模型名匹配规则：0 精确、1 前缀、2 包含、3 后缀，用于让一条元数据覆盖一批具体模型名
    /// </summary>
    [SugarColumn(ColumnName = "name_rule", IsNullable = false)]
    public int NameRule { get; init; }
}
