using System.Globalization;
using BrainrotApi.Console.Context;
using BrainrotApi.Console.Object.DataTransfer.User;
using BrainrotApi.Console.Object.View.User;
using BrainrotApi.Console.Repository.Gateway;
using BrainrotApi.Console.Repository.Infra;
using BrainrotApi.Core.Constant;
using BrainrotApi.Core.Data.Entity.Gateway;
using BrainrotApi.Core.Security;

namespace BrainrotApi.Console.Service;

/// <summary>
/// 用户自助相关的业务编排，目前只有概览统计与可用模型
/// </summary>
/// <param name="logger">日志</param>
/// <param name="userRepository">用户仓储</param>
/// <param name="logRepository">请求日志仓储</param>
/// <param name="channelGroupRepository">渠道分组仓储</param>
/// <param name="modelRepository">模型仓储</param>
/// <param name="userContext">当前请求的用户上下文</param>
public class UserService(
    ILogger<UserService> logger,
    UserRepository userRepository,
    LogRepository logRepository,
    ChannelGroupRepository channelGroupRepository,
    ModelRepository modelRepository,
    UserContext userContext)
{
    /// <summary>
    /// 趋势与模型占比的统计天数，含今天
    /// </summary>
    private const int TrendDays = 7;

    /// <summary>
    /// 最近请求返回的条数
    /// </summary>
    private const int RecentLimit = 8;

    /// <summary>
    /// 概览只关心真正调用过网关的日志：消费与报错。
    /// 充值、管理、系统、退款、登录这些不算「请求」，混进来会让请求数和消费额都对不上。
    /// </summary>
    private static readonly List<LogTypeEnum> RequestLogTypes = [LogTypeEnum.Consume, LogTypeEnum.Error];

    /// <summary>
    /// 查询概览页需要的全部数据
    /// </summary>
    /// <returns>指标卡、趋势、模型占比与最近请求</returns>
    public async Task<OverviewResponse> OverviewAsync()
    {
        var userId = RequireUserId();
        var user = await userRepository.GetByIdAsync(userId)
                   ?? throw new AuthException("用户不存在");

        // 「今天」按服务器本地时区算，不跟随请求方所在地区
        var now = DateTimeOffset.Now;
        var todayStart = new DateTimeOffset(now.Date, now.Offset);
        var rangeStart = todayStart.AddDays(-(TrendDays - 1));
        var todayStartSeconds = todayStart.ToUnixTimeSeconds();

        // 一次取回整个统计窗口，指标卡、趋势、模型占比都用这一批数据算
        var rows = await logRepository.GetUserUsageAsync(
            userId, rangeStart.ToUnixTimeSeconds(), now.ToUnixTimeSeconds(), RequestLogTypes);
        var todayRows = rows.Where(log => log.CreatedAt >= todayStartSeconds).ToList();
        var totalTokens = await logRepository.GetUserTotalTokensAsync(userId);
        var recentRows = await logRepository.GetUserLogsAsync(userId, 0, 0, 0, RecentLimit, RequestLogTypes);

        logger.LogInformation("用户 {UserId} 查询概览，近 {Days} 天共 {Count} 条请求日志", userId, TrendDays, rows.Count);

        return new OverviewResponse
        {
            Summary = BuildSummary(user.Quota, user.UsedQuota, totalTokens, todayRows),
            Trend = BuildTrend(rows),
            Models = BuildModels(rows),
            Recent = [.. recentRows.Select(ToRecentItem)]
        };
    }

    /// <summary>
    /// 查询钱包余额与累计用量
    /// </summary>
    /// <returns>剩余额度与累计已用额度</returns>
    public async Task<WalletResponse> WalletAsync()
    {
        var userId = RequireUserId();
        var user = await userRepository.GetByIdAsync(userId)
                   ?? throw new AuthException("用户不存在");

        return new WalletResponse
        {
            BalanceQuota = user.Quota,
            UsedQuota = user.UsedQuota
        };
    }

    /// <summary>
    /// 查询当前会话状态
    /// </summary>
    /// <remarks>
    /// 前端刷新页面时会调一次，用来确认令牌仍然有效并取回账号信息。
    /// 将来接入 RBAC 时，菜单树也从这里返回，前端守卫据它重建侧边栏。
    /// </remarks>
    /// <returns>用户名、昵称与邮箱</returns>
    public async Task<StatusResponse> StatusAsync()
    {
        var userId = RequireUserId();
        var user = await userRepository.GetByIdAsync(userId)
                   ?? throw new AuthException("用户不存在");

        return new StatusResponse
        {
            Username = user.Username,
            DisplayName = user.DisplayName,
            Email = user.Email
        };
    }

    /// <summary>
    /// 查询当前用户可用的渠道分组名
    /// </summary>
    /// <returns>按名字排序的渠道分组名，没有任何授权时为空列表</returns>
    public async Task<List<string>> GroupsAsync()
    {
        var userId = RequireUserId();
        var user = await userRepository.GetByIdAsync(userId)
                   ?? throw new AuthException("用户不存在");

        if (string.IsNullOrWhiteSpace(user.Group))
            return [];

        var channelGroups = await channelGroupRepository.GetChannelGroupsByUserAsync(user.Group);
        return [.. channelGroups.Select(group => group.Name).OrderBy(name => name, StringComparer.Ordinal)];
    }

    /// <summary>
    /// 查询当前用户能调到的全部模型
    /// </summary>
    /// <returns>去重排序后的模型名，没有任何可用渠道时为空列表</returns>
    public async Task<List<string>> ModelsAsync()
    {
        var userId = RequireUserId();
        var user = await userRepository.GetByIdAsync(userId)
                   ?? throw new AuthException("用户不存在");

        if (string.IsNullOrWhiteSpace(user.Group))
            return [];

        var models = await modelRepository.GetModelsByUserAsync(user.Group);

        return [.. models.Select(model => model.ModelName).OrderBy(name => name, StringComparer.Ordinal)];
    }

    /// <summary>
    /// 计算顶部指标卡；消费额与 token 只统计消费日志，报错日志不算用量
    /// </summary>
    /// <param name="balanceQuota">账户剩余额度</param>
    /// <param name="usedQuota">账户累计已用额度</param>
    /// <param name="totalTokens">累计消耗 token</param>
    /// <param name="todayRows">当天的请求日志，含消费与报错</param>
    private static OverviewSummary BuildSummary(long balanceQuota, long usedQuota, long totalTokens,
        List<LogEntity> todayRows)
    {
        var consumeRows = todayRows.Where(log => log.Type == LogTypeEnum.Consume).ToList();
        var failedRequests = todayRows.Count(log => log.Type == LogTypeEnum.Error);
        var timedRows = consumeRows.Where(log => log.UseTime > 0).ToList();

        return new OverviewSummary
        {
            BalanceQuota = balanceQuota,
            TodayQuota = consumeRows.Sum(log => (long)log.Quota),
            TodayRequests = todayRows.Count,
            TodayTokens = consumeRows.Sum(log => (long)log.PromptTokens + log.CompletionTokens),
            TotalQuota = usedQuota,
            TotalTokens = totalTokens,
            TodaySuccessRequests = consumeRows.Count,
            TodayFailedRequests = failedRequests,
            TodayAvgSeconds = timedRows.Count > 0 ? Math.Round(timedRows.Average(log => log.UseTime), 1) : 0
        };
    }

    /// <summary>
    /// 按服务器本地自然日聚合出趋势序列，没有请求的日期补零
    /// </summary>
    /// <param name="rows">统计窗口内的请求日志，含消费与报错</param>
    private static List<TrendPoint> BuildTrend(List<LogEntity> rows)
    {
        var buckets = rows
            .GroupBy(log => DateTimeOffset.FromUnixTimeSeconds(log.CreatedAt).LocalDateTime.Date)
            .ToDictionary(group => group.Key, group => group.ToList());

        var today = DateTime.Today;
        var points = new List<TrendPoint>(TrendDays);
        for (var offset = TrendDays - 1; offset >= 0; offset--)
        {
            var day = today.AddDays(-offset);
            var dayRows = buckets.GetValueOrDefault(day);
            var consumeRows = dayRows?.Where(log => log.Type == LogTypeEnum.Consume).ToList();

            points.Add(new TrendPoint
            {
                Date = day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                Requests = dayRows?.Count ?? 0,
                Tokens = consumeRows?.Sum(log => (long)log.PromptTokens + log.CompletionTokens) ?? 0,
                Quota = consumeRows?.Sum(log => (long)log.Quota) ?? 0
            });
        }

        return points;
    }

    /// <summary>
    /// 按模型汇总用量，消费高的排在前面；报错日志没有模型用量，不参与
    /// </summary>
    /// <param name="rows">统计窗口内的请求日志，含消费与报错</param>
    private static List<ModelUsageItem> BuildModels(List<LogEntity> rows)
    {
        return
        [
            .. rows
                .Where(log => log.Type == LogTypeEnum.Consume)
                .GroupBy(log => string.IsNullOrEmpty(log.ModelName) ? "未知模型" : log.ModelName)
                .Select(group => new ModelUsageItem
                {
                    ModelName = group.Key,
                    Quota = group.Sum(log => (long)log.Quota),
                    Tokens = group.Sum(log => (long)log.PromptTokens + log.CompletionTokens),
                    Requests = group.Count()
                })
                .OrderByDescending(item => item.Quota)
        ];
    }

    /// <summary>
    /// 把日志行映射成最近请求项
    /// </summary>
    /// <param name="log">日志实体</param>
    private static RecentRequestItem ToRecentItem(LogEntity log) => new()
    {
        Id = log.Id,
        CreatedAt = log.CreatedAt,
        ModelName = log.ModelName,
        TokenName = log.TokenName,
        PromptTokens = log.PromptTokens,
        CompletionTokens = log.CompletionTokens,
        Quota = log.Quota,
        UseTime = log.UseTime,
        IsStream = log.IsStream,
        Success = log.Type != LogTypeEnum.Error
    };

    /// <summary>
    /// 取当前登录用户，未登录直接失败
    /// </summary>
    /// <returns>用户 id</returns>
    private int RequireUserId()
    {
        var userId = userContext.Id;
        return userId > 0 ? userId : throw new AuthException("未登录");
    }
}
