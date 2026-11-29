using BrainrotApi.Core.Data.Entity.Infra;
using SqlSugar;

namespace BrainrotApi.Core.Data.Repository.Infra;

/// <summary>
///     两步验证备用码的读取
/// </summary>
/// <remarks>
///     对应 new-api: model/twofa.go 的 <c>TwoFactorBackupCode</c>。
///     读取时排除 <c>deleted_at</c> 非空的行，与 GORM 的软删默认行为保持一致。
/// </remarks>
public class TwoFactorBackupCodeRepository(SqlSugarClient db) : RepositoryBase<TwoFactorBackupCodeEntity>(db)
{
    /// <summary>
    ///     列出某个用户尚未使用的备用码，校验时逐个比对哈希
    /// </summary>
    /// <param name="userId">用户 id</param>
    /// <returns>未使用的备用码列表，无命中时为空集合</returns>
    public async Task<List<TwoFactorBackupCodeEntity>> ListUnusedByUserIdAsync(int userId)
    {
        return await Db.Queryable<TwoFactorBackupCodeEntity>()
            .Where(code => code.UserId == userId && code.IsUsed == false && code.DeletedAt == null)
            .ToListAsync();
    }

    /// <summary>
    ///     统计某个用户剩余可用的备用码数量
    /// </summary>
    /// <param name="userId">用户 id</param>
    /// <returns>未使用的备用码数量</returns>
    public async Task<int> CountUnusedByUserIdAsync(int userId)
    {
        return await Db.Queryable<TwoFactorBackupCodeEntity>()
            .Where(code => code.UserId == userId && code.IsUsed == false && code.DeletedAt == null)
            .CountAsync();
    }
}
