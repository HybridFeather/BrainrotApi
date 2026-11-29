using BrainrotApi.Core.Context;
using BrainrotApi.Core.Data;
using BrainrotApi.Core.Data.Repository.Infra;
using BrainrotApi.Core.Security;
using BrainrotApi.Infrastructure.Filter;
using BrainrotApi.Infrastructure.Service.Infra;
using BrainrotApi.Infrastructure.Service.Infra.BackgroundService;
using Microsoft.Extensions.Options;
using Serilog;
using SqlSugar;

namespace BrainrotApi.Infrastructure;

/// <summary>
///     管理后台后端的启动入口
/// </summary>
public static class Program
{
    /// <summary>
    ///     宿主入口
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
            // 统一响应包装
            options.Filters.Add<CustomResultFilter>();
            // 统一异常兜底
            options.Filters.Add<CustomExceptionFilter>();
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
    ///     配置日志
    /// </summary>
    /// <param name="builder">宿主构建器</param>
    private static void RegisterLogging(WebApplicationBuilder builder)
    {
        builder.Host.UseSerilog((context, services, configuration) => configuration
            .ReadFrom.Configuration(context.Configuration) // 读取 appsettings 中的 Serilog 节点
            .ReadFrom.Services(services) // 允许从 DI 取服务
            .Enrich.FromLogContext()); // 让日志带上请求 ID 等上下文
    }

    /// <summary>
    ///     注册 Service
    /// </summary>
    /// <param name="services">服务集合</param>
    private static void RegisterServices(IServiceCollection services)
    {
        // 缺失会话密钥时启动即失败，不带病运行
        services.AddOptions<AuthOptions>()
            .BindConfiguration("Auth")
            .Validate(auth => !string.IsNullOrWhiteSpace(auth.SessionSecret),
                "未配置 Auth:SessionSecret，会话密钥必须来自配置或环境变量 Auth__SessionSecret。")
            .ValidateOnStart();

        services.AddOptions<JwtConfig>()
            .BindConfiguration("Jwt")
            .ValidateOnStart();

        // 用户上下文由认证过滤器填充，按请求存活
        services.AddScoped<UserContext>();

        // 令牌签发与解析，只依赖配置，无状态
        services.AddSingleton<JwtService>();

        // 会话签发、校验与吊销，依赖仓储，按请求存活
        services.AddScoped<AuthSessionService>();

        // 认证产物定期清理，每小时一次，仅主节点执行
        services.AddHostedService<AuthCleanupBackgroundService>();

        // 会话 cookie 读写，只依赖配置，无状态
        services.AddSingleton<SessionCookieService>();

        // 认证与权限过滤器：ServiceFilter 从 DI 取实例，必须先登记
        services.AddScoped<AuthenticateFilter>();
        services.AddScoped<RbacAuthorizationFilter>();

        // 参数校验失败的响应工厂：无状态，只依赖 ILogger，单例即可
        services.AddSingleton<ModelStateResponseFactory>();

        // 业务 Service 在 Core 中新增后在此登记，例如：
        // services.AddScoped<AuthService>();
    }

    /// <summary>
    ///     注册仓储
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

        // services.AddScoped<UserRepository>();
    }

    /// <summary>
    ///     启动初始化：表结构检查、配置缓存预热等一次性动作放这里
    /// </summary>
    /// <param name="app">应用实例</param>
    private static Task InitializeAsync(WebApplication app)
    {
        // 目前没有需要初始化的内容。数据库结构由 new-api 负责，本项目不建表。
        return Task.CompletedTask;
    }
}
