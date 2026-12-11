using BrainrotApi.Core.Data.Entity.Gateway;
using BrainrotApi.Core.Data.Repository;
using SqlSugar;

namespace BrainrotApi.Gateway.Repository.Gateway;

/// <summary>
/// 令牌查询
/// </summary>
public class TokenRepository(SqlSugarClient db) : RepositoryBase<TokenEntity>(db)
{
    /// <summary>
    /// 按令牌指纹查询未删除的令牌，请求鉴权的入口
    /// </summary>
    /// <param name="keyHash">令牌明文的 SHA-256 指纹</param>
    /// <returns>不存在时返回 null；命中多条同样返回 null</returns>
    public async Task<TokenEntity?> GetByKeyHashAsync(string keyHash)
    {
        return await Db.Queryable<TokenEntity>()
            .Where(token => token.KeyHash == keyHash && token.DeletedAt == null)
            .FirstAsync();
    }
}
