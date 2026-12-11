using BrainrotApi.Core.Data.Entity.Infra;
using SqlSugar;

namespace BrainrotApi.Core.Data.Repository.Infra;

/// <summary>
/// 认证流程状态的读写
/// </summary>
public class AuthFlowRepository(SqlSugarClient db) : RepositoryBase<AuthFlowEntity>(db)
{
    /// <summary>
    /// 按流程令牌哈希查询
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
    /// 标记流程已消费，同一条流程不能再被用第二次
    /// </summary>
    /// <param name="tokenHash">流程令牌的指纹</param>
    /// <param name="consumedAt">消费时间</param>
    /// <returns>确实标记成功返回 true；流程不存在或已消费返回 false</returns>
    public async Task<bool> ConsumeAsync(string tokenHash, DateTime consumedAt)
    {
        return await Db.Updateable<AuthFlowEntity>()
            .SetColumns(flow => new AuthFlowEntity { ConsumedAt = consumedAt })
            .Where(flow => flow.TokenHash == tokenHash && flow.ConsumedAt == DateTime.MinValue)
            .ExecuteCommandHasChangeAsync();
    }
    /// <summary>
    /// 删除过期或已消费且超过保留窗口的流程
    /// </summary>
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