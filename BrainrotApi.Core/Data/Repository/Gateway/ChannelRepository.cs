using BrainrotApi.Core.Data.Entity.Gateway;
using SqlSugar;

namespace BrainrotApi.Core.Data.Repository.Gateway;

/// <summary>
///     渠道查询
/// </summary>
/// <remarks>
///     对应 new-api: model/channel.go。
/// </remarks>
public class ChannelRepository(SqlSugarClient db) : RepositoryBase<ChannelEntity>(db)
{
    /// <summary>
    ///     按状态查询渠道，用于只取某一状态的渠道，例如参与路由的启用渠道
    /// </summary>
    /// <param name="status">渠道状态值，1 启用、2 手动禁用、3 自动禁用</param>
    /// <returns>该状态下的渠道列表，无命中时为空集合</returns>
    public Task<List<ChannelEntity>> ListByStatusAsync(int status)
    {
        return Db.Queryable<ChannelEntity>()
            .Where(channel => channel.Status == status)
            .ToListAsync();
    }
}
