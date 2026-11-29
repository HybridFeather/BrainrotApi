using BrainrotApi.Gateway.Service.Gateway;

namespace BrainrotApi.Gateway;

/// <summary>
///     中转服务的启动入口
/// </summary>
/// <remarks>
///     目前只有一条链路：<c>POST /v1/chat/completions</c>，且服务内还没有真实转发。
///     渠道选择、上游调用、用量换算与消费日志都还没接入。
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
    public static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        builder.Services.AddOpenApi();
        builder.Services.AddControllers();

        RegisterServices(builder.Services);

        var app = builder.Build();

        if (app.Environment.IsDevelopment())
        {
            app.MapOpenApi();
        }

        app.UseHttpsRedirection();
        app.MapControllers();

        app.Run();
    }

    /// <summary>
    ///     注册网关自己的业务服务
    /// </summary>
    /// <param name="services">服务容器</param>
    private static void RegisterServices(IServiceCollection services)
    {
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
        services.AddScoped<ModelsService>();
        services.AddScoped<ModerationsService>();
        services.AddScoped<RealtimeService>();
        services.AddScoped<RerankService>();
        services.AddScoped<ResponsesService>();
        services.AddScoped<ToolsService>();
    }
}
