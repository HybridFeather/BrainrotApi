namespace BrainrotApi.Core.Setting;

/// <summary>
///     设置的刷新策略
/// </summary>
/// <remarks>
///     <c>infra_options</c> 只有 <c>key</c> 与 <c>value</c> 两列，没有更新时间列，
///     查不出「哪些行变了」，所以刷新只能是全量重读。表通常几百行，开销可以忽略。
/// </remarks>
public record SettingRefreshOptions
{
    /// <summary>
    ///     刷新间隔，单位秒；小于等于 0 表示关闭定时刷新
    /// </summary>
    /// <remarks>
    ///     默认 60 秒。多节点部署时这是「管理员改完设置到其他节点生效」的最大延迟。
    /// </remarks>
    public int RefreshIntervalSeconds { get; init; } = 60;
}
