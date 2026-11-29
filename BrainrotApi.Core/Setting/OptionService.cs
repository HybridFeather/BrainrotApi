using BrainrotApi.Core.Data.Repository.Infra;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace BrainrotApi.Core.Setting;

/// <summary>
///     全站设置的持有者：进程内快照 + 显式重载
/// </summary>
/// <remarks>
///     对应 new-api: model/option.go 的 <c>LoadOptionsFromDatabase</c> 与 <c>common.OptionMap</c>。
///     <para>
///         不用 <c>IMemoryCache</c> 是刻意的：缓存有淘汰策略，内存紧张时快照可能被踢掉，
///         下一次请求就会在请求线程里查库加解析——加载时机应该由我们决定，不该由缓存淘汰决定。
///     </para>
///     <para>
///         读者取 <see cref="Current" /> 只做一次引用读取，不加锁、不解析。
///         重载时构造新快照再整体替换，替换引用是原子操作，读者不会看到半新半旧的状态。
///     </para>
///     <para>
///         未实现：定时重载。多节点部署时其他节点要靠它感知变更，接入方式见 <see cref="ReloadAsync" />。
///     </para>
/// </remarks>
public class OptionService(IServiceScopeFactory scopeFactory, ILogger<OptionService> logger)
{
    private volatile SiteOptions _current = SiteOptions.Default;

    /// <summary>
    ///     当前设置快照
    /// </summary>
    public SiteOptions Current => _current;

    /// <summary>
    ///     从数据库重新加载全部设置
    /// </summary>
    /// <remarks>
    ///     解析失败时抛出，调用方决定是启动期直接崩溃（<c>ValidateOnStart</c> 的做法），
    ///     还是运行期保留旧快照并报警。
    /// </remarks>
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
