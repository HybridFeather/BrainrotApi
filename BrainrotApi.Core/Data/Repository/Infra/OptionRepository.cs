using BrainrotApi.Core.Data.Entity.Infra;
using SqlSugar;

namespace BrainrotApi.Core.Data.Repository.Infra;

/// <summary>
/// 系统配置项的读写
/// </summary>
public class OptionRepository(SqlSugarClient db) : RepositoryBase<OptionEntity>(db)
{
    /// <summary>
    /// 按配置项名称查询
    /// </summary>
    /// <param name="key">配置项名称，例如 <c>SystemName</c></param>
    /// <returns>不存在时返回 null</returns>
    public async Task<OptionEntity?> GetByKeyAsync(string key)
    {
        return await Db.Queryable<OptionEntity>()
            .Where(option => option.Key == key)
            .FirstAsync();
    }
    /// <summary>
    /// 取出全部配置项
    /// </summary>
    /// <returns>全部配置项</returns>
    public Task<List<OptionEntity>> GetAllAsync()
    {
        return Db.Queryable<OptionEntity>().ToListAsync();
    }
}