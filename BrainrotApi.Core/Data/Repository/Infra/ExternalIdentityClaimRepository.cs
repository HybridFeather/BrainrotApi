using BrainrotApi.Core.Data.Entity.Infra;
using SqlSugar;

namespace BrainrotApi.Core.Data.Repository.Infra;

/// <summary>
/// 外部身份认领的读写
/// </summary>
public class ExternalIdentityClaimRepository(SqlSugarClient db) : RepositoryBase<ExternalIdentityClaimEntity>(db)
{
    /// <summary>
    /// 按提供方与提供方侧身份查询认领记录
    /// </summary>
    /// <param name="provider">外部身份提供方</param>
    /// <param name="subject">提供方侧的用户标识</param>
    /// <returns>未被认领时返回 null</returns>
    public async Task<ExternalIdentityClaimEntity?> GetByProviderAndSubjectAsync(string provider, string subject)
    {
        return await Db.Queryable<ExternalIdentityClaimEntity>()
            .Where(claim => claim.Provider == provider && claim.Subject == subject)
            .FirstAsync();
    }

    /// <summary>
    /// 按提供方与本站用户查询该用户占用的认领记录
    /// </summary>
    /// <param name="provider">外部身份提供方</param>
    /// <param name="userId">用户 id</param>
    /// <returns>该用户尚未认领任何身份时返回 null</returns>
    public async Task<ExternalIdentityClaimEntity?> GetByProviderAndUserIdAsync(string provider, int userId)
    {
        return await Db.Queryable<ExternalIdentityClaimEntity>()
            .Where(claim => claim.Provider == provider && claim.UserId == userId)
            .FirstAsync();
    }

    /// <summary>
    /// 释放某个用户在该提供方上的认领记录
    /// </summary>
    /// <param name="provider">外部身份提供方</param>
    /// <param name="userId">用户 id</param>
    /// <returns>受影响的行数</returns>
    public async Task<int> DeleteByProviderAndUserIdAsync(string provider, int userId)
    {
        return await Db.Deleteable<ExternalIdentityClaimEntity>()
            .Where(claim => claim.Provider == provider && claim.UserId == userId)
            .ExecuteCommandAsync();
    }
}
