namespace BrainrotApi.Core.Setting;

/// <summary>
/// 限流配置，默认值与 new-api 的环境变量默认值一致
/// </summary>
public record RateLimitOptions
{
    /// <summary>
    /// 是否启用 /api 的全局限流
    /// </summary>
    public bool GlobalApiEnabled { get; init; } = true;

    /// <summary>
    /// 一个窗口内允许的请求数
    /// </summary>
    public int GlobalApiNum { get; init; } = 360;

    /// <summary>
    /// 窗口长度，秒
    /// </summary>
    public int GlobalApiDurationSeconds { get; init; } = 180;
}
