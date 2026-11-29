using BrainrotApi.Core.Setting;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace BrainrotApi.Gateway.Service.Gateway.Background;

/// <summary>
///     设置的定时重读
/// </summary>
/// <remarks>
///     启动那一次加载由 <c>Program</c> 触发，失败会直接拒绝启动；这里只负责运行期的后续刷新，
///     失败时保留旧快照并报警，不能让一次坏配置把整个网关拖垮。
///     <para>
///         对应 new-api 的行为：它靠进程内 map 加热更新接口，多节点之间没有广播，
///         各节点感知变更的时间取决于各自的刷新节奏。我们暂时用轮询对齐这一点。
///     </para>
/// </remarks>
public class OptionRefreshService(
    OptionService optionService,
    IOptions<SettingRefreshOptions> refreshOptions,
    ILogger<OptionRefreshService> logger) : BackgroundService
{
    /// <summary>
    ///     按配置的间隔循环重载设置，直到宿主停止
    /// </summary>
    /// <param name="stoppingToken">宿主停止信号</param>
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var interval = TimeSpan.FromSeconds(refreshOptions.Value.RefreshIntervalSeconds);

        if (interval <= TimeSpan.Zero)
        {
            logger.LogInformation("定时刷新已关闭，设置只在启动时加载");
            return;
        }

        logger.LogInformation("设置定时刷新已启动，间隔 {Seconds} 秒", interval.TotalSeconds);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await Task.Delay(interval, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }

            try
            {
                var loaded = await optionService.ReloadAsync();
                logger.LogDebug("设置已刷新：模型倍率 {ModelRatio} 项、分组倍率 {GroupRatio} 项",
                    loaded.Ratio.ModelRatio.Count, loaded.Ratio.GroupRatio.Count);
            }
            catch (OptionParseException exception)
            {
                // 保留旧快照继续服务，把问题暴露在日志里
                logger.LogError(exception, "设置刷新失败，继续使用上一份快照；出错的键 {Key}", exception.Key);
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "设置刷新失败，继续使用上一份快照");
            }
        }
    }
}
