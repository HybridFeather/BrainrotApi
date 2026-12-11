using BrainrotApi.Console.Object.DataTransfer.Key;
using BrainrotApi.Core.Constant;
using BrainrotApi.Core.Data.Entity.Gateway;
using BrainrotApi.Core.Data.Repository;
using SqlSugar;

namespace BrainrotApi.Console.Repository.Gateway;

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

    /// <summary>
    /// 根据条件查询
    /// </summary>
    /// <param name="request"></param>
    /// <returns></returns>
    public async Task<(List<TokenEntity> list, int totalRecords)> FindByConditionsAsync(SearchRequest request)
    {
        RefAsync<int> count = 0;
        var queryable = Db.Queryable<TokenEntity>();

        if (!string.IsNullOrEmpty(request.Name))
        {
            queryable = queryable.Where(token => request.Name.Contains(token.Name));
        }

        if (request.Status != null)
        {
            queryable = queryable.Where(token => token.Status == request.Status);
        }

        if (!string.IsNullOrEmpty(request.Group))
        {
            queryable = queryable.Where(token => token.Group == request.Group);
        }

        // 不限额度视为未耗尽，只有「限额且剩余额度归零」才算已耗尽
        if (request.QuotaState == "exhausted")
        {
            queryable = queryable.Where(token => !token.UnlimitedQuota && token.RemainQuota <= 0);
        }
        else if (request.QuotaState == "available")
        {
            queryable = queryable.Where(token => token.UnlimitedQuota || token.RemainQuota > 0);
        }

        queryable.OrderByDescending(token => token.CreatedTime);
        var items = await queryable.ToPageListAsync(request.Page, request.PageSize, count);
        return (items, count);
    }

    /// <summary>
    /// 按主键查询未删除的令牌
    /// </summary>
    /// <param name="id">令牌主键</param>
    /// <returns>不存在时返回 null</returns>
    public async Task<TokenEntity?> GetActiveByIdAsync(int id)
    {
        return await Db.Queryable<TokenEntity>()
            .Where(token => token.Id == id && token.DeletedAt == null)
            .FirstAsync();
    }

    /// <summary>
    /// 更新令牌：只写允许修改的列，额度与指纹不在其中
    /// </summary>
    /// <param name="token">令牌实体，靠主键定位</param>
    /// <returns>受影响的行数</returns>
    public override async Task<int> UpdateAsync(TokenEntity token)
    {
        return await Db.Updateable<TokenEntity>()
            .SetColumns(it => new TokenEntity
            {
                Name = token.Name,
                ExpiredTime = token.ExpiredTime,
                Group = token.Group,
                ModelLimits = token.ModelLimits,
                ModelLimitsEnabled = token.ModelLimitsEnabled,
                AllowIps = token.AllowIps
            })
            .Where(it => it.Id == token.Id && it.DeletedAt == null)
            .ExecuteCommandAsync();
    }

    /// <summary>
    /// 只改令牌状态
    /// </summary>
    /// <param name="id">令牌主键</param>
    /// <param name="status">目标状态</param>
    /// <returns>受影响的行数</returns>
    public async Task<int> UpdateStatusAsync(int id, TokenStatusEnum status)
    {
        return await Db.Updateable<TokenEntity>()
            .SetColumns(it => new TokenEntity { Status = status })
            .Where(it => it.Id == id && it.DeletedAt == null)
            .ExecuteCommandAsync();
    }

    /// <summary>
    /// 删除令牌：令牌有软删列，这里覆写成写删除时间而不是物理删除
    /// </summary>
    /// <param name="id">令牌主键</param>
    /// <returns>受影响的行数</returns>
    public override async Task<int> DeleteByIdAsync(object id)
    {
        return await Db.Updateable<TokenEntity>()
            .SetColumns(token => new TokenEntity { DeletedAt = DateTime.Now })
            .Where(token => token.Id == (int)id && token.DeletedAt == null)
            .ExecuteCommandAsync();
    }
}
