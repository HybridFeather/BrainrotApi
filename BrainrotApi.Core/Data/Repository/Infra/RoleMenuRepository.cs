using BrainrotApi.Core.Data.Entity.Infra;
using SqlSugar;

namespace BrainrotApi.Core.Data.Repository.Infra;

/// <summary>
/// 角色菜单授权查询
/// </summary>
public class RoleMenuRepository(SqlSugarClient db) : RepositoryBase<RoleMenuEntity>(db)
{
    /// <summary>
    /// 取授予该角色的全部菜单标识
    /// </summary>
    /// <param name="roleId">角色 id</param>
    /// <returns>菜单 id 列表，无授权时为空集合</returns>
    public Task<List<string>> GetMenuIdsByRoleIdAsync(int roleId)
    {
        return Db.Queryable<RoleMenuEntity>()
            .Where(grant => grant.RoleId == roleId)
            .Select(grant => grant.MenuId)
            .ToListAsync();
    }

    /// <summary>
    /// 取被授予该菜单的全部角色标识
    /// </summary>
    /// <param name="menuId">菜单 id</param>
    /// <returns>角色 id 列表，无授权时为空集合</returns>
    public Task<List<int>> GetRoleIdsByMenuIdAsync(string menuId)
    {
        return Db.Queryable<RoleMenuEntity>()
            .Where(grant => grant.MenuId == menuId)
            .Select(grant => grant.RoleId)
            .ToListAsync();
    }
}
