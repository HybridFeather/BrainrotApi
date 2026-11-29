using BrainrotApi.Core.Data.Entity.Gateway;
using SqlSugar;

namespace BrainrotApi.Core.Data.Repository.Gateway;

/// <summary>
///     令牌查询
/// </summary>
/// <remarks>
///     对应 new-api: model/token.go。
/// </remarks>
public class TokenRepository(SqlSugarClient db) : RepositoryBase<TokenEntity>(db)
{
    /// <summary>
    ///     按令牌密钥查询未删除的令牌，请求鉴权的入口
    /// </summary>
    /// <param name="key">令牌密钥，已去掉 sk- 前缀</param>
    /// <returns>不存在时返回 null；命中多条同样返回 null</returns>
    public async Task<TokenEntity?> GetByKeyAsync(string key)
    {
        return await Db.Queryable<TokenEntity>()
            .Where(token => token.Key == key && token.DeletedAt == null)
            .FirstAsync();
    }
}
