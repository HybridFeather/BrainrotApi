using BrainrotApi.Core.Data.Repository.Infra;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace BrainrotApi.Core.Setting;

/// <summary>
/// 全站设置的持有者：进程内快照 + 显式重载
/// </summary>
public class OptionService(IServiceScopeFactory scopeFactory, ILogger<OptionService> logger)
{
    private volatile SiteOptions _current = SiteOptions.Default;

    /// <summary>
    /// 当前设置快照
    /// </summary>
    public SiteOptions Current => _current;

    /// <summary>
    /// 从数据库重新加载全部设置
    /// </summary>
    /// <returns>加载成功后的快照</returns>
    /// <exception cref="OptionParseException">某项设置无法解析</exception>
    public async Task<SiteOptions> ReloadAsync()
    {
        // 服务是单例，仓储按作用域存活，每次重载开一个作用域取用
        using var scope = scopeFactory.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<OptionRepository>();

        var entities = await repository.GetAllAsync();
        var rows = entities.ToDictionary(
            option => option.Key,
            option => option.Value,
            StringComparer.Ordinal);

        var next = OptionParser.Parse(rows);
        _current = next;

        logger.LogInformation("设置已加载：模型倍率 {ModelRatio} 项、分组倍率 {GroupRatio} 项、自用模式 {SelfUseMode}",
            next.Ratio.ModelRatio.Count, next.Ratio.GroupRatio.Count, next.Operation.SelfUseModeEnabled);

        return next;
    }
}
