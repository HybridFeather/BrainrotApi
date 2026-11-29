using BrainrotApi.Core.Data.Entity.Infra;
using SqlSugar;

namespace BrainrotApi.Core.Data.Repository.Infra;

/// <summary>
///     Casbin 策略查询
/// </summary>
/// <remarks>
///     对应 new-api: model/casbin_rule.go 的 <c>CasbinRule</c> 与 service/authz/adapter.go
///     的 <c>LoadPolicy</c>。该表属于已下线的授权存储，只提供读取。
/// </remarks>
public class CasbinRuleRepository(SqlSugarClient db) : RepositoryBase<CasbinRuleEntity>(db)
{
    /// <summary>
    ///     按策略类型取出全部规则，按主键升序
    /// </summary>
    /// <param name="ptype">策略类型，现行授权模型只有 p</param>
    /// <returns>规则列表，无命中时为空集合</returns>
    public Task<List<CasbinRuleEntity>> ListByPtypeAsync(string ptype)
    {
        return Db.Queryable<CasbinRuleEntity>()
            .Where(rule => rule.Ptype == ptype)
            .OrderBy(rule => rule.Id)
            .ToListAsync();
    }
}
