using BrainrotApi.Core.Data.Entity.Gateway;
using SqlSugar;

namespace BrainrotApi.Core.Data.Repository.Gateway;

/// <summary>
///     渠道能力查询
/// </summary>
/// <remarks>
///     对应 new-api: model/ability.go。
/// </remarks>
public class AbilityRepository(SqlSugarClient db) : RepositoryBase<AbilityEntity>(db)
{
    /// <summary>
    ///     按模型名查询提供该模型的渠道能力记录，用于找出某个模型可由哪些渠道承接
    /// </summary>
    /// <param name="modelName">模型名，与渠道配置的模型清单逐项对应</param>
    /// <returns>该模型的能力记录列表，无命中时为空集合</returns>
    public Task<List<AbilityEntity>> ListByModelAsync(string modelName)
    {
        return Db.Queryable<AbilityEntity>()
            .Where(ability => ability.Model == modelName)
            .ToListAsync();
    }
}
