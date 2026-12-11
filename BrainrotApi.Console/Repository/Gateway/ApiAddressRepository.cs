using BrainrotApi.Core.Data.Entity.Gateway;
using BrainrotApi.Core.Data.Repository;
using SqlSugar;

namespace BrainrotApi.Console.Repository.Gateway;

/// <summary>
/// 网关对外地址查询
/// </summary>
public class ApiAddressRepository(SqlSugarClient db) : RepositoryBase<ApiAddressEntity>(db)
{
    /// <summary>
    /// 查询全部未删除的地址，按创建时间升序返回
    /// </summary>
    /// <returns>线路列表，没有配置时为空集合</returns>
    public async Task<List<ApiAddressEntity>> GetListAsync()
    {
        return await Db.Queryable<ApiAddressEntity>()
            .Where(address => address.IsDelete == false)
            .OrderBy(address => address.CreateTime)
            .ToListAsync();
    }
}
