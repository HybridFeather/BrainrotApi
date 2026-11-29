using BrainrotApi.Core.Data.Entity.Infra;
using SqlSugar;

namespace BrainrotApi.Core.Data.Repository.Infra;

/// <summary>
///     个人访问令牌的读写
/// </summary>
/// <remarks>
///     对应 new-api: model/user_access_token.go。
///     查令牌一律按令牌指纹走，明文令牌在仓储这一层就已经不存在了。
/// </remarks>
public class UserAccessTokenRepository(SqlSugarClient db) : RepositoryBase<UserAccessTokenEntity>(db)
{
    /// <summary>
    ///     按令牌指纹查询，鉴权链路用它把明文令牌换成令牌记录
    /// </summary>
    /// <param name="tokenHash">明文令牌的 SHA-256 指纹</param>
    /// <returns>不存在时返回 null</returns>
    public async Task<UserAccessTokenEntity?> GetByTokenHashAsync(string tokenHash)
    {
        return await Db.Queryable<UserAccessTokenEntity>()
            .Where(token => token.TokenHash == tokenHash)
            .FirstAsync();
    }

    /// <summary>
    ///     按用户与主键查询，用于确认令牌确实属于该用户
    /// </summary>
    /// <param name="userId">用户 id</param>
    /// <param name="id">令牌主键</param>
    /// <returns>不属于该用户或不存在时返回 null</returns>
    public async Task<UserAccessTokenEntity?> GetByUserAndIdAsync(int userId, int id)
    {
        return await Db.Queryable<UserAccessTokenEntity>()
            .Where(token => token.Id == id && token.UserId == userId)
            .FirstAsync();
    }

    /// <summary>
    ///     列出某个用户的全部令牌，最近创建的排在前面
    /// </summary>
    /// <param name="userId">用户 id</param>
    /// <returns>令牌列表，无命中时为空集合</returns>
    public async Task<List<UserAccessTokenEntity>> ListByUserIdAsync(int userId)
    {
        return await Db.Queryable<UserAccessTokenEntity>()
            .Where(token => token.UserId == userId)
            .OrderBy(token => token.CreatedAt, OrderByType.Desc)
            .OrderBy(token => token.Id, OrderByType.Desc)
            .ToListAsync();
    }

    /// <summary>
    ///     统计某个用户已有的令牌数，等待清理的过期令牌同样计入，用于卡住创建上限
    /// </summary>
    /// <param name="userId">用户 id</param>
    /// <returns>令牌数量</returns>
    public async Task<int> CountByUserIdAsync(int userId)
    {
        return await Db.Queryable<UserAccessTokenEntity>()
            .Where(token => token.UserId == userId)
            .CountAsync();
    }
}
