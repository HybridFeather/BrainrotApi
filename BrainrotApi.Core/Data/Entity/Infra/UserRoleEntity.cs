using SqlSugar;

namespace BrainrotApi.Core.Data.Entity.Infra;

/// <summary>
/// 用户与角色的授权关系表：一行表示某个用户被授予了某个角色，权限取并集
/// </summary>
[SugarTable("infra_user_roles")]
public record UserRoleEntity
{
    /// <summary>
    /// 主键
    /// </summary>
    [SugarColumn(ColumnName = "id", IsPrimaryKey = true, IsIdentity = true)]
    public int Id { get; init; }

    /// <summary>
    /// 用户 id
    /// </summary>
    [SugarColumn(ColumnName = "user_id", IsNullable = false)]
    public int UserId { get; init; }

    /// <summary>
    /// 角色 id
    /// </summary>
    [SugarColumn(ColumnName = "role_id", IsNullable = false)]
    public int RoleId { get; init; }
}
