using System.Text;
using Microsoft.AspNetCore.Http.Features;

namespace BrainrotApi.MockAi.Service;

/// <summary>
/// 四条假协议共用的 SSE 写出工具
/// </summary>
public static class SseWriter
{
    /// <summary>
    /// 切到 SSE：设状态码与响应头，关掉输出缓冲，并把头先推给客户端
    /// </summary>
    /// <param name="response">响应对象</param>
    /// <param name="cancellationToken">取消令牌</param>
    public static async Task StartAsync(HttpResponse response, CancellationToken cancellationToken)
    {
        response.StatusCode = StatusCodes.Status200OK;
        response.ContentType = "text/event-stream; charset=utf-8";
        response.Headers.CacheControl = "no-cache";
        response.Headers["X-Accel-Buffering"] = "no";

        if (response.HttpContext.Features.Get<IHttpResponseBodyFeature>() is { } bodyFeature)
            bodyFeature.DisableBuffering();

        await response.StartAsync(cancellationToken);
    }

    /// <summary>
    /// 写一帧并立刻冲出去
    /// </summary>
    /// <param name="response">响应对象</param>
    /// <param name="eventName">事件名，为 null 时不写 <c>event:</c> 行</param>
    /// <param name="json">帧内容，已经是 JSON 文本</param>
    /// <param name="cancellationToken">取消令牌</param>
    public static async Task WriteAsync(HttpResponse response, string? eventName, string json,
        CancellationToken cancellationToken)
    {
        var builder = new StringBuilder();
        if (!string.IsNullOrEmpty(eventName))
            builder.Append("event: ").Append(eventName).Append('\n');

        builder.Append("data: ").Append(json).Append("\n\n");

        await response.WriteAsync(builder.ToString(), cancellationToken);
        await response.Body.FlushAsync(cancellationToken);
    }

    /// <summary>
    /// 写 OpenAI 老接口的结束哨兵
    /// </summary>
    /// <param name="response">响应对象</param>
    /// <param name="cancellationToken">取消令牌</param>
    public static async Task WriteDoneAsync(HttpResponse response, CancellationToken cancellationToken)
    {
        await response.WriteAsync("data: [DONE]\n\n", cancellationToken);
        await response.Body.FlushAsync(cancellationToken);
    }

    /// <summary>
    /// 非流式分支：直接写一个完整 JSON
    /// </summary>
    /// <param name="response">响应对象</param>
    /// <param name="json">响应体</param>
    /// <param name="cancellationToken">取消令牌</param>
    public static Task WriteJsonAsync(HttpResponse response, string json, CancellationToken cancellationToken)
        => WriteJsonAsync(response, StatusCodes.Status200OK, json, cancellationToken);

    /// <summary>
    /// 用指定状态码写一个完整 JSON，用于错误响应
    /// </summary>
    /// <param name="response">响应对象</param>
    /// <param name="statusCode">HTTP 状态码</param>
    /// <param name="json">响应体</param>
    /// <param name="cancellationToken">取消令牌</param>
    public static Task WriteJsonAsync(HttpResponse response, int statusCode, string json,
        CancellationToken cancellationToken)
    {
        response.StatusCode = statusCode;
        response.ContentType = "application/json; charset=utf-8";
        return response.WriteAsync(json, cancellationToken);
    }
}
