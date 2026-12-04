namespace BrainrotApi.Core.Setting;

/// <summary>
/// 运营相关的开关与参数
/// </summary>
public record OperationOptions
{
    /// <summary>
    /// 自用模式
    /// </summary>
    public bool SelfUseModeEnabled { get; init; }

    /// <summary>
    /// 演示站模式
    /// </summary>
    public bool DemoSiteEnabled { get; init; }

    /// <summary>
    /// 默认分组名
    /// </summary>
    public string DefaultGroup { get; init; } = "default";
}
