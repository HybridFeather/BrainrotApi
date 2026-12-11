using BrainrotApi.Core.Data.Entity.Gateway;
using BrainrotApi.Core.Data.Entity.Infra;
using BrainrotApi.Core.Data.Repository;
using SqlSugar;

namespace BrainrotApi.Console.Repository.Gateway;

/// <summary>
/// 渠道分组查询
/// </summary>
public class ChannelGroupRepository(SqlSugarClient db) : RepositoryBase<ChannelGroupEntity>(db)
{
    /// <summary>
    /// 查询某个账号分组被授予的渠道分组
    /// </summary>
    /// <param name="userGroupName">账号分组名，即 users.group 的值</param>
    /// <returns>启用中的渠道分组；分组不存在、被停用或没有授权时为空集合</returns>
    public async Task<List<ChannelGroupEntity>> GetChannelGroupsByUserAsync(string userGroupName)
    {
        return await Db.Queryable<ChannelGroupEntity>()
            .InnerJoin<UserGroupChannelEntity>((channelGroup, userGroupChannel)
                => userGroupChannel.ChannelGroupId == channelGroup.Id)
            .InnerJoin<UserGroupEntity>((channelGroup, userGroupChannel, userGroup)
                => userGroup.Id == userGroupChannel.UserGroupId)
            .Where((channelGroup, userGroupChannel, userGroup) =>
                userGroup.Name == userGroupName
                && userGroup.Enabled && userGroup.IsDelete == false
                && userGroupChannel.IsDelete == false
                && channelGroup.Enabled && channelGroup.IsDelete == false)
            .Select((channelGroup, userGroupChannel, userGroup) => channelGroup)
            .ToListAsync();
    }
}
