using BrainrotApi.Core.Data.Entity.Infra;
using SqlSugar;

namespace BrainrotApi.Core.Data.Repository.Infra;

/// <summary>
/// 两步验证设置的读取
/// </summary>
public class TwoFactorRepository(SqlSugarClient db) : RepositoryBase<TwoFactorEntity>(db)
{
    /// <summary>
    /// 按用户查询两步验证设置
    /// </summary>
    /// <param name="userId">用户 id</param>
    /// <returns>用户未配置两步验证时返回 null</returns>
    public async Task<TwoFactorEntity?> GetByUserIdAsync(int userId)
    {
        return await Db.Queryable<TwoFactorEntity>()
            .Where(two => two.UserId == userId && two.DeletedAt == null)
            .FirstAsync();
    }
}
