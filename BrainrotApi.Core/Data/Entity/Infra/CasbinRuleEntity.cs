using SqlSugar;

namespace BrainrotApi.Core.Data.Entity.Infra;

/// <summary>
///     Casbin 授权策略表，一行是一条由 ptype 与 v0..v5 拼成的权限规则
/// </summary>
/// <remarks>
///     对应 new-api: model/casbin_rule.go 的 <c>CasbinRule</c>，物理表名取
///     model/table_names.go 的 <c>TableCasbinRule</c>。该表属于已下线的 Casbin
///     授权存储，只保留存量规则等待清理，不再写入新的策略。
/// </remarks>
[SugarTable("casbin_rule")]
public class CasbinRuleEntity
{
    /// <summary>
    ///     主键
    /// </summary>
    [SugarColumn(ColumnName = "id", IsPrimaryKey = true, IsIdentity = true)]
    public int Id { get; init; }

    /// <summary>
    ///     策略类型，p 为授权策略、g 为角色继承；现行授权模型只用 p
    /// </summary>
    [SugarColumn(ColumnName = "ptype", Length = 100, IsNullable = false)]
    public string Ptype { get; init; } = string.Empty;

    /// <summary>
    ///     第一个策略字段，p 策略里是被授权主体，形如 role:admin 或 user:42
    /// </summary>
    [SugarColumn(ColumnName = "v0", Length = 100, IsNullable = false)]
    public string V0 { get; init; } = string.Empty;

    /// <summary>
    ///     第二个策略字段，p 策略里是受控资源，形如 channel:read
    /// </summary>
    [SugarColumn(ColumnName = "v1", Length = 100, IsNullable = false)]
    public string V1 { get; init; } = string.Empty;

    /// <summary>
    ///     第三个策略字段，p 策略里是动作，形如 read 或 write
    /// </summary>
    [SugarColumn(ColumnName = "v2", Length = 100, IsNullable = false)]
    public string V2 { get; init; } = string.Empty;

    /// <summary>
    ///     第四个策略字段，p 策略里是效果取值 allow 或 deny，空值按 allow 处理
    /// </summary>
    [SugarColumn(ColumnName = "v3", Length = 100, IsNullable = false)]
    public string V3 { get; init; } = string.Empty;

    /// <summary>
    ///     第五个策略字段，旧版数据范围标记；非空且不为 all 时该规则按拒绝加载
    /// </summary>
    [SugarColumn(ColumnName = "v4", Length = 100, IsNullable = false)]
    public string V4 { get; init; } = string.Empty;

    /// <summary>
    ///     第六个策略字段，旧版资源归属标记；有值时同样让该规则按拒绝加载
    /// </summary>
    [SugarColumn(ColumnName = "v5", Length = 100, IsNullable = false)]
    public string V5 { get; init; } = string.Empty;
}
