using SqlSugar;

namespace BrainrotApi.Core.Data.Entity;

/// <summary>
/// 本项目自建实体的公共基础字段：UUID 主键 + 创建时间 + 软删标记
/// </summary>
/// <remarks>
/// 只给与 new-api 无关的自建表用；复刻 new-api 既有表的实体仍按原表结构单独声明主键与时间列。
/// </remarks>
public abstract record BaseEntity
{
    /// <summary>
    /// UUID v7 主键，带时间前缀，按时间递增不产生随机写扩散
    /// </summary>
    [SugarColumn(ColumnName = "id", IsPrimaryKey = true, IsNullable = false, Length = 36)]
    public virtual string Id { get; init; } = Guid.CreateVersion7().ToString();

    /// <summary>
    /// 创建时间
    /// </summary>
    [SugarColumn(ColumnName = "create_time", IsNullable = false)]
    public DateTime CreateTime { get; init; } = DateTime.Now;

    /// <summary>
    /// 是否已删除
    /// </summary>
    [SugarColumn(ColumnName = "is_delete", IsNullable = false, DefaultValue = "false")]
    public bool IsDelete { get; init; }

    /// <summary>
    /// 删除时间，未删除时为空
    /// </summary>
    [SugarColumn(ColumnName = "delete_time", IsNullable = true)]
    public DateTime? DeleteTime { get; init; }
}
