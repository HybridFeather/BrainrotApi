using BrainrotApi.Core.Data.Entity.Gateway;
using SqlSugar;

namespace BrainrotApi.Core.Data.Repository.Gateway;

/// <summary>
///     兑换码仓储
/// </summary>
/// <remarks>
///     对应 new-api: model/redemption.go。
/// </remarks>
public class RedemptionRepository(SqlSugarClient db) : RepositoryBase<RedemptionEntity>(db)
{
    /// <summary>
    ///     按兑换码明文查询未删除的兑换码记录
    /// </summary>
    /// <param name="key">兑换码明文</param>
    /// <returns>不存在时返回 null</returns>
    public async Task<RedemptionEntity?> GetByKeyAsync(string key)
    {
        return await Db.Queryable<RedemptionEntity>()
            .Where(redemption => redemption.Key == key && redemption.DeletedAt == null)
            .FirstAsync();
    }
}
