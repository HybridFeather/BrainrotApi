using SqlSugar;

namespace BrainrotApi.Core.Data.Entity.Infra;

/// <summary>
///     旧版授权角色表，按 key 记录角色的名称、说明与排序
/// </summary>
/// <remarks>
///     对应 new-api: model/authz_role.go 的 <c>AuthzRole</c>，物理表名取
///     model/table_names.go 的 <c>TableAuthzRole</c>。与 <see cref="RoleEntity" /> 并存，
///     属于已下线的授权存储，只为保留存量数据而映射。
/// </remarks>
[SugarTable("authz_roles")]
public class AuthzRoleEntity
{
    /// <summary>
    ///     主键
    /// </summary>
    [SugarColumn(ColumnName = "id", IsPrimaryKey = true, IsIdentity = true)]
    public int Id { get; init; }

    /// <summary>
    ///     角色的稳定标识，种子数据靠它做幂等写入
    /// </summary>
    [SugarColumn(ColumnName = "key", Length = 64, IsNullable = false)]
    public string Key { get; init; } = string.Empty;

    /// <summary>
    ///     角色显示名
    /// </summary>
    [SugarColumn(ColumnName = "name", Length = 100, IsNullable = false)]
    public string Name { get; init; } = string.Empty;

    /// <summary>
    ///     角色说明
    /// </summary>
    [SugarColumn(ColumnName = "description", ColumnDataType = "text", IsNullable = false)]
    public string Description { get; init; } = string.Empty;

    /// <summary>
    ///     是否为内置角色，内置角色不随种子重置被改写
    /// </summary>
    [SugarColumn(ColumnName = "built_in", IsNullable = false)]
    public bool BuiltIn { get; init; }

    /// <summary>
    ///     是否启用
    /// </summary>
    [SugarColumn(ColumnName = "enabled", IsNullable = false)]
    public bool Enabled { get; init; }

    /// <summary>
    ///     显示顺序，值小的排在前面
    /// </summary>
    [SugarColumn(ColumnName = "sort", IsNullable = false)]
    public int Sort { get; init; }

    /// <summary>
    ///     创建时间，Unix 秒
    /// </summary>
    [SugarColumn(ColumnName = "created_at", IsNullable = false)]
    public long CreatedAt { get; init; }

    /// <summary>
    ///     最后更新时间，Unix 秒
    /// </summary>
    [SugarColumn(ColumnName = "updated_at", IsNullable = false)]
    public long UpdatedAt { get; init; }
}
