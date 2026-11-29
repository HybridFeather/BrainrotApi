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
    /// <summary>
    ///     删除过期或已消费且超过保留窗口的流程
    /// </summary>
    /// <remarks>
    ///     未消费的行 consumed_at 为 NULL。SQL 里 NULL 参与比较结果为假，
    ///     所以这里用「不等于哨兵值且早于截止时间」表达「已消费且已过期」，NULL 行自然被排除。
    /// </remarks>
    /// <param name="cutoff">截止时间，早于它的记录可删</param>
    /// <returns>受影响行数</returns>
    public async Task<int> DeleteExpiredAsync(DateTime cutoff)
    {
        return await Db.Deleteable<AuthFlowEntity>()
            .Where(flow => flow.ExpiresAt < cutoff
                           || (flow.ConsumedAt != DateTime.MinValue && flow.ConsumedAt < cutoff))
            .ExecuteCommandAsync();
    }
}