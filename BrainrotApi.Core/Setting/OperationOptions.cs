namespace BrainrotApi.Core.Setting;

/// <summary>
///     运营相关的开关与参数
/// </summary>
/// <remarks>
///     对应 new-api: setting/operation_setting。
///     这里只放转发面判断要用到的部分，其余（签到、通知、支付、兑换）等做到对应功能再加。
/// </remarks>
public record OperationOptions
{
    /// <summary>
    ///     自用模式
    /// </summary>
    /// <remarks>
    ///     对应 new-api: setting/operation_setting 的 <c>SelfUseModeEnabled</c>。
    ///     开启后允许使用没有配置计费价格的模型——自建自用时不必为每个模型填价格。
    ///     关闭时，未配置价格的模型不出现在模型列表里，也不能被请求。
    /// </remarks>
    public bool SelfUseModeEnabled { get; init; }

    /// <summary>
    ///     演示站模式
    /// </summary>
    /// <remarks>
    ///     对应 new-api 的 <c>DemoSiteEnabled</c>，演示站会限制部分写操作。当前未接入任何行为。
    /// </remarks>
    public bool DemoSiteEnabled { get; init; }

    /// <summary>
    ///     默认分组名
    /// </summary>
    /// <remarks>
    ///     对应 new-api: setting/ratio_setting 里的 <c>default</c> 分组。
    ///     用户或令牌没指定分组时按它取值。
    /// </remarks>
    public string DefaultGroup { get; init; } = "default";
}
