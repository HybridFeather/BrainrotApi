using BrainrotApi.Core.Data.Entity.Infra;
using SqlSugar;

namespace BrainrotApi.Core.Data.Repository.Infra;

/// <summary>
///     系统配置项的读写
/// </summary>
/// <remarks>
///     对应 new-api: model/option.go。
/// </remarks>
public class OptionRepository(SqlSugarClient db) : RepositoryBase<OptionEntity>(db)
{
    /// <summary>
    ///     按配置项名称查询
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
    ///     取出全部配置项
    /// </summary>
    /// <remarks>
    ///     表里只有 <c>key</c> 与 <c>value</c>，没有更新时间列，查不出「哪些行变了」，
    ///     所以重载只能全量读取。几百行的开销可以忽略。
    /// </remarks>
    /// <returns>全部配置项</returns>
    public Task<List<OptionEntity>> GetAllAsync()
    {
        return Db.Queryable<OptionEntity>().ToListAsync();
    }
}