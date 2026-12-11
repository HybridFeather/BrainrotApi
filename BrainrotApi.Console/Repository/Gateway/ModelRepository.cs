using BrainrotApi.Core.Data.Entity.Gateway;
using BrainrotApi.Core.Data.Entity.Infra;
using SqlSugar;

namespace BrainrotApi.Console.Repository.Gateway;

/// <summary>
/// 模型可用性查询
/// </summary>
public class ModelRepository(SqlSugarClient db)
{
    /// <summary>
    /// 渠道状态：1 表示启用，停用的渠道不对外提供模型
    /// </summary>
    private const int ChannelStatusEnabled = 1;

    /// <summary>
    /// 查询某个账号分组能调到的模型
    /// </summary>
    /// <remarks>
    /// 链路是 users.group → user_groups → gateway_user_group_channels
    /// → gateway_channel_groups → channels → gateway_channel_models → models。
    /// 渠道与模型的对应关系取自 <c>gateway_channel_models</c>；已弃用的
    /// <c>gateway_abilities</c> 与 <c>channels.models</c> 都不参与。
    /// 每一环都必须存在才算可用，因此全部用 inner join。
    /// </remarks>
    /// <param name="userGroupName">账号分组名，即 users.group 的值</param>
    /// <returns>去重后的模型实体；没有任何可用渠道时为空集合</returns>
    public async Task<List<ModelEntity>> GetModelsByUserAsync(string userGroupName)
    {
        return await db.Queryable<ModelEntity>()
            .InnerJoin<ChannelModelEntity>((model, channelModel) => channelModel.ModelName == model.ModelName)
            .InnerJoin<ChannelEntity>((model, channelModel, channel) => channel.Id == channelModel.ChannelId)
            .InnerJoin<ChannelGroupEntity>((model, channelModel, channel, channelGroup)
                => channelGroup.Id == channel.Group)
            .InnerJoin<UserGroupChannelEntity>((model, channelModel, channel, channelGroup, userGroupChannel)
                => userGroupChannel.ChannelGroupId == channelGroup.Id)
            .InnerJoin<UserGroupEntity>((model, channelModel, channel, channelGroup, userGroupChannel, userGroup)
                => userGroup.Id == userGroupChannel.UserGroupId)
            .Where((model, channelModel, channel, channelGroup, userGroupChannel, userGroup) =>
                userGroup.Name == userGroupName
                && userGroup.Enabled && userGroup.IsDelete == false
                && userGroupChannel.IsDelete == false
                && channelGroup.Enabled && channelGroup.IsDelete == false
                && channel.Status == ChannelStatusEnabled
                && channelModel.IsDelete == false
                && model.DeletedAt == null)
            .Select((model, channelModel, channel, channelGroup, userGroupChannel, userGroup) => model)
            .Distinct()
            .ToListAsync();
    }
}
