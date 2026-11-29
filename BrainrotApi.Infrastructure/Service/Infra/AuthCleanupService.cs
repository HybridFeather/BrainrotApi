using BrainrotApi.Core.Constant;
using BrainrotApi.Core.Data.Repository.Infra;
using BrainrotApi.Core.Security;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace BrainrotApi.Infrastructure.Service.Infra;

/// <summary>
///     认证产物的定期清理：过期会话、已吊销会话、过期的一次性认证流程与访问令牌
/// </summary>
/// <remarks>
///     对应 new-api: service/auth_cleanup.go 的 <c>cleanupAuthArtifacts</c>，
///     以及 model/user_session.go、model/auth_flow.go、model/user_access_token.go 里的删除条件。
///     只由主节点执行，见 <see cref="AuthCleanupWorker" />。
/// </remarks>
public class AuthCleanupService(
    UserSessionRepository userSessionRepository,
    AuthFlowRepository authFlowRepository,
    UserAccessTokenRepository userAccessTokenRepository,
    IOptions<AuthOptions> authOptions,
    ILogger<AuthCleanupService> logger)
{
    private const int SessionCleanupScanLimit = 1000;
    private const int SessionCleanupBatchSize = 500;
    private const int AccessTokenCleanupBatchSize = 500;

    /// <summary>
    ///     一次性认证流程在过期或被消费之后保留多久再删除
    /// </summary>
    private static readonly TimeSpan AuthFlowCleanupRetention = TimeSpan.FromHours(24);

    /// <summary>
    ///     执行一轮清理
    /// </summary>
    public async Task CleanupAsync()
    {
        var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        var options = authOptions.Value;

        await CheckHourlyIssuanceAsync(now);

        var issuanceCutoff = now - options.IssuanceWindowSeconds;
        var revokedBefore = now - options.UserSessionRevokedRetentionDays * 24L * 60 * 60;

        if (options.UserSessionRevokedRetentionDays <= 0 || options.IssuanceWindowSeconds <= 0)
        {
            logger.LogWarning("清理参数不合法，跳过本轮：保留天数 {RetentionDays}，签发窗口 {WindowSeconds} 秒",
                options.UserSessionRevokedRetentionDays, options.IssuanceWindowSeconds);
            return;
        }

        await DeleteExpiredSessionsAsync(now, issuanceCutoff, revokedBefore);
        await DeleteRevokedSessionsAsync(revokedBefore, issuanceCutoff);

        var flowCutoff = DateTime.UtcNow.Add(-AuthFlowCleanupRetention);
        var flows = await authFlowRepository.DeleteExpiredAsync(flowCutoff);
        if (flows > 0) logger.LogInformation("清理过期认证流程 {Count} 条", flows);

        var accessTokenBefore = now - options.UserSessionRevokedRetentionDays * 24L * 60 * 60;
        var tokens = await userAccessTokenRepository.DeleteExpiredAsync(accessTokenBefore, AccessTokenCleanupBatchSize);
        if (tokens > 0) logger.LogInformation("清理过期访问令牌 {Count} 条", tokens);
    }

    /// <summary>
    ///     统计最近一小时签发的会话数，超过阈值只记错误日志
    /// </summary>
    /// <param name="now">当前 Unix 秒</param>
    private async Task CheckHourlyIssuanceAsync(long now)
    {
        try
        {
            var count = await userSessionRepository.CountCreatedAfterAsync(now - 3600);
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
    /// <param name="expiredBefore">过期时间早于该值的会话可删</param>
    /// <param name="issuanceCutoff">创建时间必须早于该值，避免删掉刚签发就过期的会话</param>
    /// <param name="revokedBefore">吊销时间早于该值的已吊销会话可删</param>
    private async Task DeleteExpiredSessionsAsync(long expiredBefore, long issuanceCutoff, long revokedBefore)
    {
        while (true)
        {
            var sids = await userSessionRepository.ListExpiredSidsAsync(
                expiredBefore, issuanceCutoff, revokedBefore, SessionCleanupScanLimit);
            if (sids.Count == 0) return;

            for (var start = 0; start < sids.Count; start += SessionCleanupBatchSize)
            {
                var batch = sids.Skip(start).Take(SessionCleanupBatchSize).ToList();
                await userSessionRepository.DeleteExpiredByIdsAsync(batch, expiredBefore, issuanceCutoff, revokedBefore);
            }
        }
    }

    /// <summary>
    ///     删除已吊销且超过保留窗口的会话
    /// </summary>
    /// <param name="revokedBefore">吊销时间早于该值的会话可删</param>
    /// <param name="issuanceCutoff">创建时间必须早于该值</param>
    private async Task DeleteRevokedSessionsAsync(long revokedBefore, long issuanceCutoff)
    {
        while (true)
        {
            var sids = await userSessionRepository.ListRevokedSidsAsync(
                revokedBefore, issuanceCutoff, UserSessionStatus.Revoked, SessionCleanupScanLimit);
            if (sids.Count == 0) return;

            for (var start = 0; start < sids.Count; start += SessionCleanupBatchSize)
            {
                var batch = sids.Skip(start).Take(SessionCleanupBatchSize).ToList();
                await userSessionRepository.DeleteRevokedByIdsAsync(batch, revokedBefore, issuanceCutoff);
            }
        }
    }
}
