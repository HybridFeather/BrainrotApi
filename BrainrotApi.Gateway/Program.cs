namespace BrainrotApi.Gateway;

/// <summary>
///     中转服务的启动入口
/// </summary>
/// <remarks>
///     目前只有骨架：<c>/v1/*</c> 转发管线、渠道选择与计费都还没接入。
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

        var app = builder.Build();

        if (app.Environment.IsDevelopment())
        {
            app.MapOpenApi();
        }

        app.UseHttpsRedirection();

        app.Run();
    }
}
