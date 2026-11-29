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
/// <param name="db">数据库客户端</param>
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
}
