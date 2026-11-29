using BrainrotApi.Core.Data.Entity.Infra;
using SqlSugar;

namespace BrainrotApi.Core.Data.Repository.Infra;

/// <summary>
///     角色查询
/// </summary>
/// <remarks>
///     对应 new-api: model/role.go 的 <c>GetRoleByKey</c> 与 <c>GetAllRoles</c>。
/// </remarks>
public class RoleRepository(SqlSugarClient db) : RepositoryBase<RoleEntity>(db)
{
    /// <summary>
    ///     按稳定标识查询未删除的角色
    /// </summary>
    /// <param name="key">角色 key</param>
    /// <returns>不存在时返回 null</returns>
    public async Task<RoleEntity?> GetByKeyAsync(string key)
    {
        return await Db.Queryable<RoleEntity>()
            .Where(role => role.Key == key && role.DeletedAt == null)
            .FirstAsync();
    }

    /// <summary>
    ///     取全部未删除的角色，按显示顺序排列
    /// </summary>
    /// <returns>角色列表，无数据时为空集合</returns>
    public async Task<List<RoleEntity>> ListOrderedAsync()
    {
        return await Db.Queryable<RoleEntity>()
            .Where(role => role.DeletedAt == null)
            .OrderBy(role => new { role.Sort, role.Id })
            .ToListAsync();
    }
}
