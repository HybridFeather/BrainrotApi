using BrainrotApi.Core.Constant;
using BrainrotApi.Core.Data.Repository.Infra;
using BrainrotApi.Core.Security;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace BrainrotApi.Infrastructure.Service.Infra.BackgroundService;

/// <summary>
///     认证产物的定期清理：过期会话、已吊销会话、过期的一次性认证流程与访问令牌
/// </summary>
/// <remarks>
///     对应 new-api: service/auth_cleanup.go 的 <c>StartAuthArtifactCleanup</c> 与 <c>cleanupAuthArtifacts</c>，
///     以及 model/user_session.go、model/auth_flow.go、model/user_access_token.go 里的删除条件。
///     启动时先跑一次再进入等待；只有主节点执行，避免多节点重复清理。
/// </remarks>
public class AuthCleanupBackgroundService(
    IServiceScopeFactory scopeFactory,
    IOptions<AuthOptions> authOptions,
    ILogger<AuthCleanupBackgroundService> logger) : Microsoft.Extensions.Hosting.BackgroundService
{
    private const int SessionCleanupScanLimit = 1000;
    private const int SessionCleanupBatchSize = 500;
    private const int AccessTokenCleanupBatchSize = 500;

    /// <summary>
    ///     执行间隔
    /// </summary>
    private static readonly TimeSpan Interval = TimeSpan.FromHours(1);

    /// <summary>
    ///     一次性认证流程在过期或被消费之后保留多久再删除
    /// </summary>
    private static readonly TimeSpan AuthFlowRetention = TimeSpan.FromHours(24);

    /// <summary>
    ///     循环执行清理，直到宿主停止
    /// </summary>
    /// <param name="stoppingToken">宿主停止信号</param>
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!authOptions.Value.IsMasterNode)
        {
            logger.LogInformation("当前是非主节点，不启动认证产物清理");
            return;
        }

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await CleanupOnceAsync();
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "认证产物清理执行失败，将在下一轮重试");
            }

            try
            {
                await Task.Delay(Interval, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }
        }
    }

    /// <summary>
    ///     执行一轮清理
    /// </summary>
    private async Task CleanupOnceAsync()
    {
        // 后台任务是单例，仓储按作用域存活，每轮开一个作用域取用
        using var scope = scopeFactory.CreateScope();
        var provider = scope.ServiceProvider;
        var sessionRepository = provider.GetRequiredService<UserSessionRepository>();
        var flowRepository = provider.GetRequiredService<AuthFlowRepository>();
        var accessTokenRepository = provider.GetRequiredService<UserAccessTokenRepository>();

        var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        var options = authOptions.Value;
        var retentionSeconds = options.UserSessionRevokedRetentionDays * 24L * 60 * 60;

        await ReportHourlyIssuanceAsync(sessionRepository, now);

        if (options.UserSessionRevokedRetentionDays <= 0 || options.IssuanceWindowSeconds <= 0)
        {
            logger.LogWarning("清理参数不合法，跳过本轮：保留天数 {RetentionDays}，签发窗口 {WindowSeconds} 秒",
                options.UserSessionRevokedRetentionDays, options.IssuanceWindowSeconds);
            return;
        }

        var issuanceCutoff = now - options.IssuanceWindowSeconds;
        var revokedBefore = now - retentionSeconds;

        await DeleteExpiredSessionsAsync(sessionRepository, now, issuanceCutoff, revokedBefore);
        await DeleteRevokedSessionsAsync(sessionRepository, revokedBefore, issuanceCutoff);

        var flowCutoff = DateTime.UtcNow.Add(-AuthFlowRetention);
        var removedFlows = await flowRepository.DeleteExpiredAsync(flowCutoff);
        if (removedFlows > 0) logger.LogInformation("清理过期认证流程 {Count} 条", removedFlows);

        var removedTokens = await accessTokenRepository.DeleteExpiredAsync(revokedBefore, AccessTokenCleanupBatchSize);
        if (removedTokens > 0) logger.LogInformation("清理过期访问令牌 {Count} 条", removedTokens);
    }

    /// <summary>
    ///     统计最近一小时签发的会话数，超过阈值只记错误日志
    /// </summary>
    /// <param name="sessionRepository">会话仓储</param>
    /// <param name="now">当前 Unix 秒</param>
    private async Task ReportHourlyIssuanceAsync(UserSessionRepository sessionRepository, long now)
    {
        try
        {
            var count = await sessionRepository.CountCreatedAfterAsync(now - 3600);
            if (count > authOptions.Value.UserSessionHourlyAlertThreshold)
                logger.LogError("近一小时签发会话数超过告警阈值：实际 {Count}，阈值 {Threshold}，窗口 3600 秒",
                    count, authOptions.Value.UserSessionHourlyAlertThreshold);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "统计近一小时签发会话数失败");
        }
    }

    /// <summary>
    ///     删除既已过期、又不在签发观察窗口内、且不在吊销保留窗口内的会话
    /// </summary>
    /// <param name="sessionRepository">会话仓储</param>
    /// <param name="expiredBefore">过期时间早于该值的会话可删</param>
    /// <param name="issuanceCutoff">创建时间必须早于该值，避免删掉刚签发就过期的会话</param>
    /// <param name="revokedBefore">吊销时间早于该值的已吊销会话可删</param>
    private async Task DeleteExpiredSessionsAsync(
        UserSessionRepository sessionRepository, long expiredBefore, long issuanceCutoff, long revokedBefore)
    {
        while (true)
        {
            var sids = await sessionRepository.ListExpiredSidsAsync(
                expiredBefore, issuanceCutoff, revokedBefore, SessionCleanupScanLimit);
            if (sids.Count == 0) return;

            for (var start = 0; start < sids.Count; start += SessionCleanupBatchSize)
            {
                var batch = sids.Skip(start).Take(SessionCleanupBatchSize).ToList();
                await sessionRepository.DeleteExpiredByIdsAsync(batch, expiredBefore, issuanceCutoff, revokedBefore);
            }
        }
    }

    /// <summary>
    ///     删除已吊销且超过保留窗口的会话
    /// </summary>
    /// <param name="sessionRepository">会话仓储</param>
    /// <param name="revokedBefore">吊销时间早于该值的会话可删</param>
    /// <param name="issuanceCutoff">创建时间必须早于该值</param>
    private async Task DeleteRevokedSessionsAsync(
        UserSessionRepository sessionRepository, long revokedBefore, long issuanceCutoff)
    {
        while (true)
        {
            var sids = await sessionRepository.ListRevokedSidsAsync(
                revokedBefore, issuanceCutoff, UserSessionStatus.Revoked, SessionCleanupScanLimit);
            if (sids.Count == 0) return;

            for (var start = 0; start < sids.Count; start += SessionCleanupBatchSize)
            {
                var batch = sids.Skip(start).Take(SessionCleanupBatchSize).ToList();
                await sessionRepository.DeleteRevokedByIdsAsync(batch, revokedBefore, issuanceCutoff);
            }
        }
    }
}
