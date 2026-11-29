using BrainrotApi.Core.Data.Entity.Infra;
using SqlSugar;

namespace BrainrotApi.Core.Data.Repository.Infra;

/// <summary>
///     两步验证设置的读取
/// </summary>
/// <remarks>
///     对应 new-api: model/twofa.go。
///     读取时排除 <c>deleted_at</c> 非空的行，与 GORM 的软删默认行为保持一致；
///     失败计数与锁定状态的推进需要"读到再条件更新"，属于业务逻辑，留在服务层。
/// </remarks>
public class TwoFactorRepository(SqlSugarClient db) : RepositoryBase<TwoFactorEntity>(db)
{
    /// <summary>
    ///     按用户查询两步验证设置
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
