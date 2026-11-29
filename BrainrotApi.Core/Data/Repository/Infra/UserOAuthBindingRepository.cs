using BrainrotApi.Core.Data.Entity.Infra;
using SqlSugar;

namespace BrainrotApi.Core.Data.Repository.Infra;

/// <summary>
///     用户与自定义 OAuth 提供方的绑定读写
/// </summary>
/// <remarks>
///     对应 new-api: model/user_oauth_binding.go。
///     两处查询分别对应"某用户在某提供方上的绑定"和"某提供方账号被谁占用"，
///     解绑按用户与提供方定位，不走主键。
/// </remarks>
public class UserOAuthBindingRepository(SqlSugarClient db) : RepositoryBase<UserOAuthBindingEntity>(db)
{
    /// <summary>
    ///     查询某用户在某提供方上的绑定
    /// </summary>
    /// <param name="userId">用户 id</param>
    /// <param name="providerId">自定义 OAuth 提供方 id</param>
    /// <returns>未绑定时返回 null</returns>
    public async Task<UserOAuthBindingEntity?> GetByUserIdAndProviderIdAsync(int userId, int providerId)
    {
        return await Db.Queryable<UserOAuthBindingEntity>()
            .Where(binding => binding.UserId == userId && binding.ProviderId == providerId)
            .FirstAsync();
    }

    /// <summary>
    ///     列出某个用户的全部第三方绑定
    /// </summary>
    /// <param name="userId">用户 id</param>
    /// <returns>绑定列表，无命中时为空集合</returns>
    public async Task<List<UserOAuthBindingEntity>> ListByUserIdAsync(int userId)
    {
        return await Db.Queryable<UserOAuthBindingEntity>()
            .Where(binding => binding.UserId == userId)
            .ToListAsync();
    }

    /// <summary>
    ///     按提供方与其侧的用户标识查询绑定，用于判断该第三方账号是否已被占用
    /// </summary>
    /// <param name="providerId">自定义 OAuth 提供方 id</param>
    /// <param name="providerUserId">提供方侧的用户标识</param>
    /// <returns>未被绑定时返回 null</returns>
    public async Task<UserOAuthBindingEntity?> GetByProviderIdAndProviderUserIdAsync(int providerId,
        string providerUserId)
    {
        return await Db.Queryable<UserOAuthBindingEntity>()
            .Where(binding => binding.ProviderId == providerId && binding.ProviderUserId == providerUserId)
            .FirstAsync();
    }

    /// <summary>
    ///     解绑某用户在某提供方上的账号
    /// </summary>
    /// <param name="userId">用户 id</param>
    /// <param name="providerId">自定义 OAuth 提供方 id</param>
    /// <returns>受影响的行数</returns>
    public async Task<int> DeleteByUserIdAndProviderIdAsync(int userId, int providerId)
    {
        return await Db.Deleteable<UserOAuthBindingEntity>()
            .Where(binding => binding.UserId == userId && binding.ProviderId == providerId)
            .ExecuteCommandAsync();
    }
}
