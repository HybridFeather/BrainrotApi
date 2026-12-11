using SqlSugar;

namespace BrainrotApi.Core.Data.Entity.Infra;

/// <summary>
/// 系统配置表，以键值对形式存放全部可在运行期修改的设置项
/// </summary>
[SugarTable("infra_options")]
public record OptionEntity
{
    /// <summary>
    /// 配置项名称，全局唯一，例如 <c>SystemName</c>、<c>ModelRatio</c>
    /// </summary>
    [SugarColumn(ColumnName = "key", IsPrimaryKey = true, IsNullable = false)]
    public string Key { get; init; } = string.Empty;

    /// <summary>
    /// 配置项取值；布尔与数值同样以字符串保存，倍率、分组这类结构化配置则存序列化后的 JSON 文本
    /// </summary>
    [SugarColumn(ColumnName = "value",ColumnDataType = "text", IsNullable = true)]
    public string Value { get; init; } = string.Empty;
}