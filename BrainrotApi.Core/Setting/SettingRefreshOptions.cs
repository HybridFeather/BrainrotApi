namespace BrainrotApi.Core.Setting;

/// <summary>
/// 设置的刷新策略
/// </summary>
public record SettingRefreshOptions
{
    /// <summary>
    /// 刷新间隔，单位秒；小于等于 0 表示关闭定时刷新
    /// </summary>
    public int RefreshIntervalSeconds { get; init; } = 60;
}
