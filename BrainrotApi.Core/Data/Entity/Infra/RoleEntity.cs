using SqlSugar;

namespace BrainrotApi.Core.Data.Entity.Infra;

/// <summary>
///     角色表，用户通过 users.role_id 绑定到唯一角色，该角色被授予的菜单在 infra_role_menus
/// </summary>
/// <remarks>
///     <para>
///         对应 new-api: model/role.go 的 <c>Role</c>，物理表名取 model/table_names.go 的
///         <c>TableInfraRoles</c>。
///     </para>
///     <para>
///         超级用户跳过一切权限检查；staff 标记管理角色，它可以管理非 staff 的用户，
///         staff 角色之间不能互相管理。两个标志本身都不授予权限，真正的授权来自菜单。
///     </para>
/// </remarks>
[SugarTable("infra_roles")]
public class RoleEntity
{
    /// <summary>
    ///     主键
    /// </summary>
    [SugarColumn(ColumnName = "id", IsPrimaryKey = true, IsIdentity = true)]
    public int Id { get; init; }

    /// <summary>
    ///     角色的稳定标识，初始化流程靠它做幂等写入，建好后不应变更
    /// </summary>
    [SugarColumn(ColumnName = "key", Length = 32, IsNullable = false)]
    public string Key { get; init; } = string.Empty;

    /// <summary>
    ///     角色名的 i18n key，控制台按当前语言渲染成显示文本
    /// </summary>
    [SugarColumn(ColumnName = "name_key", Length = 128, IsNullable = false)]
    public string NameKey { get; init; } = string.Empty;

    /// <summary>
    ///     是否超级用户，为真时通过所有权限检查，不查菜单授权
    /// </summary>
    [SugarColumn(ColumnName = "superuser", IsNullable = false)]
    public bool Superuser { get; init; }

    /// <summary>
    ///     是否管理角色，只有管理角色能进用户管理，且不能管理同类角色
    /// </summary>
    [SugarColumn(ColumnName = "staff", IsNullable = false)]
    public bool Staff { get; init; }

    /// <summary>
    ///     是否内置角色，内置角色不允许修改或删除
    /// </summary>
    [SugarColumn(ColumnName = "built_in", IsNullable = false)]
    public bool BuiltIn { get; init; }

    /// <summary>
    ///     显示顺序，值小的排在前面
    /// </summary>
    [SugarColumn(ColumnName = "sort", IsNullable = false)]
    public int Sort { get; init; }

    /// <summary>
    ///     是否启用，停用的角色不参与授权
    /// </summary>
    [SugarColumn(ColumnName = "enabled", IsNullable = false)]
    public bool Enabled { get; init; }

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

    /// <summary>
    ///     软删时间，非空表示该角色已删除
    /// </summary>
    [SugarColumn(ColumnName = "deleted_at", IsNullable = true)]
    public DateTime? DeletedAt { get; init; }
}
