using SqlSugar;

namespace BrainrotApi.Core.Data.Entity.Infra;

/// <summary>
/// 角色与菜单的授权关系表，一行表示某个角色被授予了某个菜单
/// </summary>
[SugarTable("infra_role_menus")]
public record RoleMenuEntity
{
    /// <summary>
    /// 主键
    /// </summary>
    [SugarColumn(ColumnName = "id", IsPrimaryKey = true, IsIdentity = true)]
    public int Id { get; init; }

    /// <summary>
    /// 被授权的角色 id
    /// </summary>
    [SugarColumn(ColumnName = "role_id", IsNullable = false)]
    public int RoleId { get; init; }

    /// <summary>
    /// 被授予的菜单 id
    /// </summary>
    [SugarColumn(ColumnName = "menu_id", Length = 64, IsNullable = false)]
    public string MenuId { get; init; } = string.Empty;
}