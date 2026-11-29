using SqlSugar;

namespace BrainrotApi.Core.Data.Entity.Infra;

/// <summary>
///     系统配置表，以键值对形式存放全部可在运行期修改的设置项
/// </summary>
/// <remarks>
///     对应 new-api: model/option.go 的 <c>Option</c>。
///     <c>key</c> 是 PostgreSQL 保留字，写查询条件时依赖 SqlSugar 给标识符加引号。
/// </remarks>
[SugarTable("infra_options")]
public class OptionEntity
{
    /// <summary>
    ///     配置项名称，全局唯一，例如 <c>SystemName</c>、<c>ModelRatio</c>
    /// </summary>
    [SugarColumn(ColumnName = "key", IsPrimaryKey = true, IsNullable = false)]
    public string Key { get; init; } = string.Empty;

    /// <summary>
    ///     配置项取值；布尔与数值同样以字符串保存，倍率、分组这类结构化配置则存序列化后的 JSON 文本
    /// </summary>
    [SugarColumn(ColumnName = "value", IsNullable = false)]
    public string Value { get; init; } = string.Empty;
}
