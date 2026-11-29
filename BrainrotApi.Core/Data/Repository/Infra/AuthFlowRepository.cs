using BrainrotApi.Core.Data.Entity.Infra;
using SqlSugar;

namespace BrainrotApi.Core.Data.Repository.Infra;

/// <summary>
///     认证流程状态的读写
/// </summary>
/// <remarks>
///     对应 new-api: model/auth_flow.go。
///     流程令牌的哈希唯一，按哈希取到记录后由调用方校验用途、过期与是否已消费。
/// </remarks>
public class AuthFlowRepository(SqlSugarClient db) : RepositoryBase<AuthFlowEntity>(db)
{
    /// <summary>
    ///     按流程令牌哈希查询
    /// </summary>
    /// <param name="tokenHash">流程令牌的 HMAC 值</param>
    /// <returns>不存在时返回 null</returns>
    public async Task<AuthFlowEntity?> GetByTokenHashAsync(string tokenHash)
    {
        return await Db.Queryable<AuthFlowEntity>()
            .Where(flow => flow.TokenHash == tokenHash)
            .FirstAsync();
    }
}
