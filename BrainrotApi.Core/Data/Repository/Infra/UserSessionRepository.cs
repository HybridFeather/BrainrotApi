using BrainrotApi.Core.Constant;
using BrainrotApi.Core.Data.Entity.Infra;
using SqlSugar;

namespace BrainrotApi.Core.Data.Repository.Infra;

/// <summary>
///     登录会话的读写
/// </summary>
/// <remarks>
///     对应 new-api: model/user_session.go。暂未实现缓存层，每次都走数据库。
/// </remarks>
public class UserSessionRepository(SqlSugarClient db)
{
    /// <summary>
    ///     按会话标识查询
    /// </summary>
    /// <param name="sid">会话标识</param>
    /// <returns>不存在时返回 null</returns>
    public async Task<UserSessionEntity?> GetBySidAsync(string sid)
    {
        return await db.Queryable<UserSessionEntity>()
            .Where(session => session.Sid == sid)
            .FirstAsync();
    }

    /// <summary>
    ///     新建会话
    /// </summary>
    /// <param name="session">会话实体</param>
    /// <returns>插入行数为 1 时返回 true</returns>
    public async Task<bool> CreateAsync(UserSessionEntity session)
    {
        return await db.Insertable(session).ExecuteCommandAsync() > 0;
    }

    /// <summary>
    ///     统计用户当前有效的会话数
    /// </summary>
    /// <param name="userId">用户 id</param>
    /// <param name="now">当前 Unix 秒</param>
    /// <returns>有效会话数量</returns>
    public async Task<int> CountActiveAsync(int userId, long now)
    {
        return await db.Queryable<UserSessionEntity>()
            .Where(session => session.UserId == userId
                              && session.Status == UserSessionStatus.Active
                              && session.ExpiresAt > now
                              && session.RevokedAt == 0)
            .CountAsync();
    }

    /// <summary>
    ///     统计用户在给定时间点之后创建的会话数，用于限制签发频率
    /// </summary>
    /// <param name="userId">用户 id</param>
    /// <param name="createdAfter">起始 Unix 秒</param>
    /// <returns>会话数量</returns>
    public async Task<int> CountCreatedSinceAsync(int userId, long createdAfter)
    {
        return await db.Queryable<UserSessionEntity>()
            .Where(session => session.UserId == userId && session.CreatedAt >= createdAfter)
            .CountAsync();
    }

    /// <summary>
    ///     吊销用户的全部会话
    /// </summary>
    /// <param name="userId">用户 id</param>
    /// <param name="reason">吊销原因，写入审计字段</param>
    /// <param name="now">当前 Unix 秒</param>
    /// <returns>受影响的行数</returns>
    public async Task<int> RevokeAllAsync(int userId, string reason, long now)
    {
        return await db.Updateable<UserSessionEntity>()
            .SetColumns(session => new UserSessionEntity
            {
                Status = UserSessionStatus.Revoked,
                RevokedAt = now,
                RevokedReason = reason
            })
            .Where(session => session.UserId == userId && session.RevokedAt == 0)
            .ExecuteCommandAsync();
    }
    /// <summary>
    ///     统计指定时间之后创建的会话数，不区分用户，供签发频率告警使用
    /// </summary>
    /// <param name="createdAfter">起始 Unix 秒</param>
    /// <returns>会话数量</returns>
    public async Task<int> CountCreatedAfterAsync(long createdAfter)
    {
        return await db.Queryable<UserSessionEntity>()
            .Where(session => session.CreatedAt > createdAfter)
            .CountAsync();
    }

    /// <summary>
    ///     扫描可清理的过期会话，一次最多取 <paramref name="limit" /> 条
    /// </summary>
    /// <param name="expiredBefore">过期时间早于该值</param>
    /// <param name="issuanceCutoff">创建时间不晚于该值，避免删掉刚签发就过期的会话</param>
    /// <param name="revokedBefore">已吊销会话的吊销时间早于该值才可删</param>
    /// <param name="limit">单次扫描上限</param>
    /// <returns>会话标识列表</returns>
    public async Task<List<string>> ListExpiredSidsAsync(
        long expiredBefore, long issuanceCutoff, long revokedBefore, int limit)
    {
        return await db.Queryable<UserSessionEntity>()
            .Where(session => session.ExpiresAt < expiredBefore
                              && session.CreatedAt <= issuanceCutoff
                              && (session.Status != UserSessionStatus.Revoked || session.RevokedAt <= 0 || session.RevokedAt < revokedBefore))
            .OrderBy(session => session.ExpiresAt)
            .Take(limit)
            .Select(session => session.Sid)
            .ToListAsync();
    }

    /// <summary>
    ///     按标识批量删除过期会话，条件与扫描一致，避免误删并发中被刷新的行
    /// </summary>
    /// <param name="sids">会话标识列表</param>
    /// <param name="expiredBefore">过期时间早于该值</param>
    /// <param name="issuanceCutoff">创建时间不晚于该值</param>
    /// <param name="revokedBefore">已吊销会话的吊销时间早于该值</param>
    /// <returns>受影响行数</returns>
    public async Task<int> DeleteExpiredByIdsAsync(
        List<string> sids, long expiredBefore, long issuanceCutoff, long revokedBefore)
    {
        return await db.Deleteable<UserSessionEntity>()
            .Where(session => sids.Contains(session.Sid)
                              && session.ExpiresAt < expiredBefore
                              && session.CreatedAt <= issuanceCutoff
                              && (session.Status != UserSessionStatus.Revoked || session.RevokedAt <= 0 || session.RevokedAt < revokedBefore))
            .ExecuteCommandAsync();
    }

    /// <summary>
    ///     扫描超过保留窗口的已吊销会话
    /// </summary>
    /// <param name="revokedBefore">吊销时间早于该值</param>
    /// <param name="issuanceCutoff">创建时间不晚于该值</param>
    /// <param name="revokedStatus">已吊销状态的取值</param>
    /// <param name="limit">单次扫描上限</param>
    /// <returns>会话标识列表</returns>
    public async Task<List<string>> ListRevokedSidsAsync(
        long revokedBefore, long issuanceCutoff, string revokedStatus, int limit)
    {
        return await db.Queryable<UserSessionEntity>()
            .Where(session => session.Status == revokedStatus
                              && session.RevokedAt > 0
                              && session.RevokedAt < revokedBefore
                              && session.CreatedAt <= issuanceCutoff)
            .OrderBy(session => session.RevokedAt)
            .Take(limit)
            .Select(session => session.Sid)
            .ToListAsync();
    }

    /// <summary>
    ///     按标识批量删除已吊销会话
    /// </summary>
    /// <param name="sids">会话标识列表</param>
    /// <param name="revokedBefore">吊销时间早于该值</param>
    /// <param name="issuanceCutoff">创建时间不晚于该值</param>
    /// <returns>受影响行数</returns>
    public async Task<int> DeleteRevokedByIdsAsync(List<string> sids, long revokedBefore, long issuanceCutoff)
    {
        return await db.Deleteable<UserSessionEntity>()
            .Where(session => sids.Contains(session.Sid)
                              && session.RevokedAt > 0
                              && session.RevokedAt < revokedBefore
                              && session.CreatedAt <= issuanceCutoff)
            .ExecuteCommandAsync();
    }
}