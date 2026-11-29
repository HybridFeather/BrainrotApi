using BrainrotApi.Core.Data.Entity.Infra;
using SqlSugar;

namespace BrainrotApi.Core.Data.Repository.Infra;

/// <summary>
///     菜单查询
/// </summary>
/// <remarks>
///     对应 new-api: model/menu.go 的 <c>GetMenuById</c>、<c>GetAllMenus</c> 与
///     <c>GetAllEnabledMenus</c>。
/// </remarks>
public class MenuRepository(SqlSugarClient db) : RepositoryBase<MenuEntity>(db)
{
    /// <summary>
    ///     按稳定标识查询未删除的菜单
    /// </summary>
    /// <param name="id">菜单 id，例如 ops.channel.query</param>
    /// <returns>不存在时返回 null</returns>
    public async Task<MenuEntity?> GetByIdAsync(string id)
    {
        return await Db.Queryable<MenuEntity>()
            .Where(menu => menu.Id == id && menu.DeletedAt == null)
            .FirstAsync();
    }

    /// <summary>
    ///     取全部未删除的菜单，按导航树的遍历顺序排列
    /// </summary>
    /// <returns>菜单列表，无数据时为空集合</returns>
    public async Task<List<MenuEntity>> ListOrderedAsync()
    {
        return await Db.Queryable<MenuEntity>()
            .Where(menu => menu.DeletedAt == null)
            .OrderBy(menu => new { menu.Sort, menu.Id })
            .ToListAsync();
    }

    /// <summary>
    ///     取全部已启用且未删除的菜单，即可以授予角色的那一批
    /// </summary>
    /// <returns>菜单列表，无数据时为空集合</returns>
    public async Task<List<MenuEntity>> ListEnabledOrderedAsync()
    {
        return await Db.Queryable<MenuEntity>()
            .Where(menu => menu.Enabled && menu.DeletedAt == null)
            .OrderBy(menu => new { menu.Sort, menu.Id })
            .ToListAsync();
    }
}
