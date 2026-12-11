using System.Text.Json.Serialization;
using BrainrotApi.Console.Object.View.User;

namespace BrainrotApi.Console.Object.DataTransfer.User;

/// <summary>
/// 概览响应：一次请求返回页面需要的全部数据
/// </summary>
/// <remarks>
/// 四块内容同属一屏、同一次加载、同一批日志，拆成多个接口只会让同一个时间窗口
/// 被重复查询，所以合并成一个页面级聚合。
/// </remarks>
public record OverviewResponse
{
    /// <summary>
    /// 顶部指标卡
    /// </summary>
    [JsonPropertyName("summary")]
    public OverviewSummary Summary { get; init; } = new();

    /// <summary>
    /// 按日期升序排列的用量趋势，没有请求的日期补零
    /// </summary>
    [JsonPropertyName("trend")]
    public List<TrendPoint> Trend { get; init; } = [];

    /// <summary>
    /// 各模型用量，按消费额度降序
    /// </summary>
    [JsonPropertyName("models")]
    public List<ModelUsageItem> Models { get; init; } = [];

    /// <summary>
    /// 最近请求，最新在前
    /// </summary>
    [JsonPropertyName("recent")]
    public List<RecentRequestItem> Recent { get; init; } = [];
}

/// <summary>
/// 钱包响应体
/// </summary>
public record WalletResponse
{
    /// <summary>
    /// 剩余额度
    /// </summary>
    [JsonPropertyName("balance_quota")]
    public long BalanceQuota { get; init; }

    /// <summary>
    /// 累计已用额度
    /// </summary>
    [JsonPropertyName("used_quota")]
    public long UsedQuota { get; init; }
}

/// <summary>
/// 会话状态响应体
/// </summary>
/// <remarks>
/// 前端每次刷新页面会调一次，用来确认会话仍然有效并拿到展示用的账号信息。
/// 接入 RBAC 后，菜单权限也挂在这个响应里返回，前端守卫据此重建侧边栏。
/// </remarks>
public record StatusResponse
{
    /// <summary>
    /// 登录用户名，创建后不可修改
    /// </summary>
    [JsonPropertyName("username")]
    public string Username { get; init; } = string.Empty;

    /// <summary>
    /// 昵称，可修改
    /// </summary>
    [JsonPropertyName("display_name")]
    public string DisplayName { get; init; } = string.Empty;

    /// <summary>
    /// 邮箱，登录凭据，不开放修改
    /// </summary>
    [JsonPropertyName("email")]
    public string Email { get; init; } = string.Empty;
}