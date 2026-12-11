using SqlSugar;

namespace BrainrotApi.Core.Data.Entity.Gateway;

/// <summary>
/// 用户分组与渠道分组的对应关系表：一行表示某个用户分组可用某个渠道分组
/// </summary>
/// <remarks>
/// 一个用户分组可以对应多个渠道分组，因此这里是多行；同一对组合不允许重复。
/// </remarks>
[SugarTable("gateway_user_group_channels")]
public record UserGroupChannelEntity : BaseEntity
{
    /// <summary>
    /// 用户分组 id，指向 <c>user_groups</c>
    /// </summary>
    [SugarColumn(ColumnName = "user_group_id", Length = 36, IsNullable = false)]
    public string UserGroupId { get; init; } = string.Empty;

    /// <summary>
    /// 渠道分组 id，指向 <c>gateway_channel_groups</c>
    /// </summary>
    [SugarColumn(ColumnName = "channel_group_id", Length = 36, IsNullable = false)]
    public string ChannelGroupId { get; init; } = string.Empty;
}
