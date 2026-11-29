using BrainrotApi.Core.Data.Entity.Infra;
using SqlSugar;

namespace BrainrotApi.Core.Data.Repository.Infra;

/// <summary>
///     角色菜单授权查询
/// </summary>
/// <remarks>
///     对应 new-api: model/role_menu.go 的 <c>GetMenuIdsByRoleId</c> 与
///     <c>GetRoleIdsByMenuId</c>。批量改写授权的事务编排留在 Service 层。
/// </remarks>
public class RoleMenuRepository(SqlSugarClient db) : RepositoryBase<RoleMenuEntity>(db)
{
    /// <summary>
    ///     取授予该角色的全部菜单标识
    /// </summary>
    /// <param name="roleId">角色 id</param>
    /// <returns>菜单 id 列表，无授权时为空集合</returns>
    public Task<List<string>> ListMenuIdsByRoleIdAsync(int roleId)
    {
        return Db.Queryable<RoleMenuEntity>()
            .Where(grant => grant.RoleId == roleId)
            .Select(grant => grant.MenuId)
            .ToListAsync();
    }

    /// <summary>
    ///     取被授予该菜单的全部角色标识
    /// </summary>
    /// <param name="menuId">菜单 id</param>
    /// <returns>角色 id 列表，无授权时为空集合</returns>
    public Task<List<int>> ListRoleIdsByMenuIdAsync(string menuId)
    {
        return Db.Queryable<RoleMenuEntity>()
            .Where(grant => grant.MenuId == menuId)
            .Select(grant => grant.RoleId)
            .ToListAsync();
    }
}
