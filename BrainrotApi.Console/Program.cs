using BrainrotApi.Console.Filter;
using BrainrotApi.Console.Service;
using BrainrotApi.Console.Service.Infra;
using BrainrotApi.Console.Service.Infra.Background;
using BrainrotApi.Core.Context;
using BrainrotApi.Core.Data;
using BrainrotApi.Core.Data.Repository.Infra;
using BrainrotApi.Core.Filter;
using BrainrotApi.Core.Object.Business;
using BrainrotApi.Core.Security;
using BrainrotApi.Core.Setting;
using Microsoft.Extensions.Options;
using Serilog;
using SqlSugar;

namespace BrainrotApi.Console;

/// <summary>
/// 管理后台后端的启动入口
/// </summary>
public static class Program
{
    /// <summary>
    /// 宿主入口
    /// </summary>
    /// <param name="args">启动参数</param>
    public static async Task Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        if (builder.Environment.IsDevelopment())
            builder.Services.AddCors(options =>
            {
                options.AddDefaultPolicy(policy =>
                {
                    // 允许任何来源（比 AllowAnyOrigin 更宽，支持携带凭据）
                    policy.SetIsOriginAllowed(_ => true)
                        .AllowAnyMethod()
                        .AllowAnyHeader()
                        .AllowCredentials();
                });
            });

        builder.Services.AddControllers(options =>
        {
            // 全局限流：纯内存判断，先挡掉超额的，别让它去查库
            options.Filters.Add<GlobalApiRateLimitFilter>(-1200);
            // 访问令牌审计：认出 PAT 就记账，被拒掉的也要留痕
            options.Filters.Add<AccessTokenAuditFilter>(-1100);
            // 统一响应包装
            options.Filters.Add<DefaultResultFilter>();
            // 统一异常兜底
            options.Filters.Add<DefaultExceptionFilter>();
        }).ConfigureApiBehaviorOptions(options =>
        {
            // 模型校验失败会直接短路，不进异常过滤器；从容器里取工厂，保证它能拿到注入的依赖
            options.InvalidModelStateResponseFactory = context =>
                context.HttpContext.RequestServices
                    .GetRequiredService<ModelStateResponseFactory>()
                    .Create(context);
        });

        // 上游 HTTP 调用
        builder.Services.AddHttpClient();

        // 过滤器需要读写 HttpContext.Items
        builder.Services.AddHttpContextAccessor();

        builder.Services.AddOpenApi();

        RegisterLogging(builder);
        RegisterServices(builder.Services);
        RegisterRepositories(builder.Services);

        var app = builder.Build();

        await InitializeAsync(app);

        if (app.Environment.IsDevelopment()) app.MapOpenApi();

        app.UseSerilogRequestLogging();
        app.UseHttpsRedirection();
        app.UseCors();
        app.MapControllers();

        await app.RunAsync();
    }

    /// <summary>
    /// 配置日志
    /// </summary>
    /// <param name="builder">宿主构建器</param>
    private static void RegisterLogging(WebApplicationBuilder builder)
    {
        // Serilog 装配出错时默认静默，这行让原因能打到 stderr
        Serilog.Debugging.SelfLog.Enable(message => System.Console.Error.WriteLine($"[Serilog自诊断] {message}"));

        // 读取 appsettings.json 里的 Serilog 节点，环境覆盖走 appsettings.{环境}.json
        builder.Host.UseSerilog((context, services, configuration) => configuration
            .ReadFrom.Configuration(context.Configuration)
            .ReadFrom.Services(services)
            .Enrich.FromLogContext());
    }

    /// <summary>
    /// 注册 Service
    /// </summary>
    /// <param name="services">服务集合</param>
    private static void RegisterServices(IServiceCollection services)
    {
        // 缺失会话密钥时启动即失败，不带病运行
        services.AddOptions<AuthOptions>()
            .BindConfiguration("Auth")
            .Validate(auth => !string.IsNullOrWhiteSpace(auth.SessionSecret),
                "未配置 Auth:SessionSecret，会话密钥必须来自配置或环境变量 Auth__SessionSecret")
            .ValidateOnStart();

        services.AddOptions<JwtOptions>()
            .BindConfiguration("Jwt")
            .Validate(jwt => !string.IsNullOrWhiteSpace(jwt.Audience),
                "未配置 Jwt:Audience，会话密钥必须来自配置或环境变量 Jwt__Audience")
            .ValidateOnStart();
        // 用户上下文由认证过滤器填充，按请求存活
        services.AddScoped<UserContext>();
        // 限流参数，缺省值写在 RateLimitOptions 里，配置可覆盖
        services.AddOptions<RateLimitOptions>()
            .BindConfiguration("RateLimit")
            .ValidateOnStart();
        // 限流计数器放进程内缓存，空闲二十分钟自动淘汰
        services.AddMemoryCache();
        // 按指纹查个人访问令牌，供访问令牌审计使用
        services.AddScoped<AccessTokenResolver>();
        // 令牌签发与解析，只依赖配置，无状态
        services.AddSingleton<JwtService>();
        // 认证产物定期清理，每小时一次，仅主节点执行
        services.AddHostedService<AuthCleanupService>();
        // 会话 cookie 读写，只依赖配置，无状态
        services.AddSingleton<SessionCookieService>();
        // 认证与权限过滤器：ServiceFilter 从 DI 取实例，必须先登记
        services.AddScoped<AuthenticateFilter>();
        // 参数校验失败的响应工厂：无状态，只依赖 ILogger，单例即可
        services.AddSingleton<ModelStateResponseFactory>();
        
        // 会话签发、校验与吊销，依赖仓储，按请求存活
        services.AddScoped<AuthService>();
    }

    /// <summary>
    /// 注册仓储
    /// </summary>
    /// <param name="services">服务集合</param>
    private static void RegisterRepositories(IServiceCollection services)
    {
        // 直接用 SqlSugar 自带的 ConnectionConfig 作为 Options 类型；缺连接串时启动即失败
        services.AddOptions<ConnectionConfig>()
            .Configure<IConfiguration>(SqlSugarSetup.ApplyDefaults)
            .ValidateOnStart();

        // 数据库客户端按请求创建
        services.AddScoped<SqlSugarClient>(provider =>
        {
            var options = provider.GetRequiredService<IOptions<ConnectionConfig>>();
            var logger = provider.GetRequiredService<ILogger<SqlSugarClient>>();
            return SqlSugarSetup.GetClient(options.Value, logger);
        });

        // 仓储在 Core 中新增后在此登记
        services.AddScoped<UserRepository>();
        services.AddScoped<UserSessionRepository>();
        // 访问令牌审计要写审计表，也要查令牌表
        services.AddScoped<AuditLogRepository>();
        services.AddScoped<UserAccessTokenRepository>();

        // services.AddScoped<UserRepository>();
    }

    /// <summary>
    /// 启动初始化：表结构检查、配置缓存预热等一次性动作放这里
    /// </summary>
    /// <param name="app">应用实例</param>
    private static Task InitializeAsync(WebApplication app)
    {
        // 目前没有需要初始化的内容。数据库结构由 new-api 负责，本项目不建表。
        return Task.CompletedTask;
    }
}
