using BrainrotApi.Core.Context;
using BrainrotApi.Core.Data;
using BrainrotApi.Core.Data.Repository.Gateway;
using BrainrotApi.Core.Data.Repository.Infra;
using BrainrotApi.Core.Setting;
using BrainrotApi.Gateway.Filter;
using BrainrotApi.Gateway.Service.Gateway;
using BrainrotApi.Gateway.Service.Gateway.Background;
using BrainrotApi.Gateway.Service.Gateway.Upstream;
using Microsoft.Extensions.Options;
using SqlSugar;

namespace BrainrotApi.Gateway;

/// <summary>
///     中转服务的启动入口
/// </summary>
/// <remarks>
///     <b>演示阶段：数据库与设置都没接。</b>仓储、<c>OptionService</c> 与令牌鉴权整段注释掉了，
///     宿主不读库也能启动，只为验证 <c>POST /v1/chat/completions</c> 的流式响应。
///     <para>
///     因此当前只有这条链路是活的，且返回的是写死的演示文章；<c>/v1/models</c> 因为
///     <c>ModelsService</c> 一并摘掉而不可用。渠道选择、上游调用、用量换算与消费日志都还没接入。
///     </para>
///     <para>
///     <c>/v1</c> 面走上游契约，**不注册**管理面的 <c>BaseResponse</c> 包装与异常兜底过滤器。
///     </para>
/// </remarks>
public class Program
{
    /// <summary>
    ///     启动宿主
    /// </summary>
    /// <param name="args">命令行参数</param>
    public static async Task Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        builder.Services.AddOpenApi();

        builder.Services.AddControllers(options =>
        {
            // 全部 /v1 端点都要令牌鉴权，与 Go 版把中间件挂在 /v1 路由组同效。
            // 暂时注释：鉴权要读 tokens / users 两张表，而演示阶段还没建库。
            // 恢复时与下面 RegisterRepositories 的调用一起打开。
            // options.Filters.Add<TokenAuthFilter>();
        });

        // 控制器是 POCO、不继承 ControllerBase，要拿 HttpResponse 只能靠访问器
        builder.Services.AddHttpContextAccessor();

        RegisterServices(builder.Services);
        RegisterUpstreams(builder.Services);

        // 暂时注释：数据库还没建，实体与仓储只是"代码先写好"的状态。
        // 打开它意味着启动时必须给出 ConnectionStrings:DefaultConnection，否则启动即失败。
        // 恢复时同时打开本方法、TokenAuthFilter 注册，以及下面 ReloadAsync 的调用。
        // RegisterRepositories(builder.Services);

        var app = builder.Build();

        if (app.Environment.IsDevelopment())
        {
            app.MapOpenApi();
        }

        // 设置是扣费的输入，读坏了就别启动，不要带着错的倍率对外服务
        //await app.Services.GetRequiredService<OptionService>().ReloadAsync();

        app.UseHttpsRedirection();

        // 演示页：wwwroot/index.html 直接由静态文件中间件托管，不需要任何外部资源
        app.UseDefaultFiles();
        app.UseStaticFiles();

        app.MapControllers();

        await app.RunAsync();
    }

    /// <summary>
    ///     注册网关自己的业务服务
    /// </summary>
    /// <param name="services">服务容器</param>
    private static void RegisterServices(IServiceCollection services)
    {
        // 转发面的上下文由令牌鉴权过滤器写入 HttpContext.Items，按请求存活。
        // 与管理面的 UserContext 是两套：这里认 API 令牌，那边认登录会话。
        services.AddScoped<GatewayContext>();

        // 转发服务按请求存活：后续要持有请求级的上下文（渠道、用量、日志标识）
        services.AddScoped<AlphaService>();
        services.AddScoped<AudioService>();
        services.AddScoped<ChatService>();
        services.AddScoped<CompletionsService>();
        services.AddScoped<EditsService>();
        services.AddScoped<EmbeddingsService>();
        services.AddScoped<EnginesService>();
        services.AddScoped<FilesService>();
        services.AddScoped<FineTunesService>();
        services.AddScoped<ImagesService>();
        services.AddScoped<MessagesService>();
        // 暂时注释：ModelsService 依赖 AbilityRepository 与 OptionService，两者随数据库一起摘掉了。
        // 演示阶段不碰 /v1/models，恢复数据库接线后再打开。
        // services.AddScoped<ModelsService>();
        services.AddScoped<ModerationsService>();
        services.AddScoped<RealtimeService>();
        services.AddScoped<RerankService>();
        services.AddScoped<ResponsesService>();
        services.AddScoped<ToolsService>();
    }

    /// <summary>
    ///     注册上游适配器
    /// </summary>
    /// <param name="services">服务容器</param>
    private static void RegisterUpstreams(IServiceCollection services)
    {
        // 上游是 BrainrotApi.MockAi，端口在它自己的 launchSettings 里。
        // 超时不设在 HttpClient 上：默认 100 秒会把长流掐断，交给 CancellationToken 控制。
        // PooledConnectionLifetime 用来避免长命连接把 DNS 变更固定住。
        services.AddSingleton(new HttpClient(new SocketsHttpHandler
        {
            PooledConnectionLifetime = TimeSpan.FromMinutes(5)
        })
        {
            Timeout = Timeout.InfiniteTimeSpan
        });

        // 四条协议各一个实现，无状态，用完即弃。
        // 注册具体类型而不是 IUpstream：由 ChatService 里的 switch 决定用哪个。
        services.AddTransient<OpenAiOldUpstream>();
        services.AddTransient<OpenAiNewUpstream>();
        services.AddTransient<ClaudeUpstream>();
        services.AddTransient<GeminiUpstream>();
    }

    /// <summary>
    ///     注册数据访问
    /// </summary>
    /// <param name="services">服务容器</param>
    private static void RegisterRepositories(IServiceCollection services)
    {
        // 两个宿主连同一个库，连接串键名与管理面保持一致
        services.AddOptions<ConnectionConfig>()
            .Configure<IConfiguration>(SqlSugarSetup.ApplyDefaults)
            .ValidateOnStart();

        services.AddScoped<SqlSugarClient>(provider =>
        {
            var options = provider.GetRequiredService<IOptions<ConnectionConfig>>();
            var logger = provider.GetRequiredService<ILogger<SqlSugarClient>>();
            return SqlSugarSetup.GetClient(options.Value, logger);
        });

        // 网关用到的表；Core 中新增后在此登记
        services.AddScoped<TokenRepository>();
        services.AddScoped<ChannelRepository>();
        services.AddScoped<AbilityRepository>();
        services.AddScoped<ModelRepository>();

        // 令牌鉴权要读用户状态
        services.AddScoped<UserRepository>();

        // 全站设置从 options 表读：启动时加载一次，运行期由 OptionRefreshService 定时重载
        services.AddScoped<OptionRepository>();

        // 全站设置是进程级快照，注册为单例；重载时自己开作用域取仓储
        services.AddSingleton<OptionService>();

        // 运行期定时重读设置，间隔可配；配成 0 则只在启动时加载
        services.AddOptions<SettingRefreshOptions>()
            .BindConfiguration("Setting")
            .ValidateOnStart();
        services.AddHostedService<OptionRefreshService>();
    }
}
