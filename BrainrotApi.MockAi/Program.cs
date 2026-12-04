namespace BrainrotApi.MockAi;

/// <summary>
/// 模拟上游的启动入口
/// </summary>
public class Program
{
    /// <summary>
    /// 启动宿主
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
