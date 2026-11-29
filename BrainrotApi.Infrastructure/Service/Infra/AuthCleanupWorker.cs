using BrainrotApi.Core.Security;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace BrainrotApi.Infrastructure.Service.Infra;

/// <summary>
///     认证产物清理的后台循环，每小时执行一次
/// </summary>
/// <remarks>
///     对应 new-api: service/auth_cleanup.go 的 <c>StartAuthArtifactCleanup</c>。
///     与 Go 版一致，启动时先跑一次再进入等待；只有主节点执行，避免多节点重复清理。
/// </remarks>
public class AuthCleanupWorker(
    IServiceScopeFactory scopeFactory,
    IOptions<AuthOptions> authOptions,
    ILogger<AuthCleanupWorker> logger) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromHours(1);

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
                // 清理服务依赖仓储，作用域与服务同寿命，不能在单例里长期持有
                using var scope = scopeFactory.CreateScope();
                await scope.ServiceProvider.GetRequiredService<AuthCleanupService>().CleanupAsync();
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
}
