namespace BrainrotApi.MockAi;

/// <summary>
///     模拟上游的启动入口
/// </summary>
/// <remarks>
///     这个宿主只做一件事：按四家真实 API 的**响应形状**吐同一篇文章，
///     用来验证网关的协议转换。它不认令牌、不查库、不算计费。
///     <para>
///         四条路由各自模仿一家：
///         <c>/v1/chat/completions</c>（OpenAI 老接口，<c>data: [DONE]</c> 收尾）、
///         <c>/v1/responses</c>（OpenAI 新接口，带类型的事件）、
///         <c>/v1/messages</c>（Claude，<c>event:</c> 与 <c>data:</c> 成对）、
///         <c>/v1beta/models/{model}:streamGenerateContent</c>（Gemini，只有 data 帧、无结束哨兵）。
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

        builder.Services.AddControllers();

        // 控制器是 POCO、不继承 ControllerBase，写响应要靠访问器拿 HttpContext
        builder.Services.AddHttpContextAccessor();

        var app = builder.Build();

        app.MapControllers();

        app.Run();
    }
}
