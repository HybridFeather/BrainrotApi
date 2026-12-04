using System.Buffers;
using System.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;

namespace BrainrotApi.Core.Response;

/// <summary>
/// 面向客户端的响应写出工具，只管 HTTP 传输层
/// </summary>
public static class ClientResponseWriter
{
    /// <summary>
    /// SSE 的 Content-Type
    /// </summary>
    public const string SseContentType = "text/event-stream; charset=utf-8";

    /// <summary>
    /// JSON 的 Content-Type
    /// </summary>
    public const string JsonContentType = "application/json; charset=utf-8";

    /// <summary>
    /// 切到 SSE：设状态码与响应头，关掉输出缓冲，并把头先推给客户端
    /// </summary>
    /// <param name="response">响应对象</param>
    /// <param name="cancellationToken">取消令牌</param>
    public static async Task StartSseAsync(HttpResponse response, CancellationToken cancellationToken)
    {
        response.StatusCode = StatusCodes.Status200OK;
        response.ContentType = SseContentType;
        response.Headers.CacheControl = "no-cache";
        response.Headers["X-Accel-Buffering"] = "no";

        if (response.HttpContext.Features.Get<IHttpResponseBodyFeature>() is { } bodyFeature)
            bodyFeature.DisableBuffering();

        await response.StartAsync(cancellationToken);
    }

    /// <summary>
    /// 写一帧 SSE 并立刻冲出去
    /// </summary>
    /// <param name="response">响应对象</param>
    /// <param name="eventName">事件名，为 null 时不写 <c>event:</c> 行</param>
    /// <param name="json">帧内容，已经是 JSON 文本</param>
    /// <param name="cancellationToken">取消令牌</param>
    public static async Task WriteFrameAsync(HttpResponse response, string? eventName, string json,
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
    /// 写一个完整的 JSON 响应
    /// </summary>
    /// <param name="response">响应对象</param>
    /// <param name="json">响应体</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>写出的任务</returns>
    public static Task WriteJsonAsync(HttpResponse response, string json, CancellationToken cancellationToken)
        => WriteJsonAsync(response, StatusCodes.Status200OK, json, cancellationToken);

    /// <summary>
    /// 用指定状态码写一个完整的 JSON 响应
    /// </summary>
    /// <param name="response">响应对象</param>
    /// <param name="statusCode">HTTP 状态码</param>
    /// <param name="json">响应体</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>写出的任务</returns>
    public static Task WriteJsonAsync(HttpResponse response, int statusCode, string json,
        CancellationToken cancellationToken)
        => WriteBodyAsync(response, statusCode, JsonContentType, json, cancellationToken);

    /// <summary>
    /// 用指定的状态码与 Content-Type 写一段文本
    /// </summary>
    /// <param name="response">响应对象</param>
    /// <param name="statusCode">HTTP 状态码</param>
    /// <param name="contentType">内容类型</param>
    /// <param name="body">响应体</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>写出的任务</returns>
    public static async Task WriteBodyAsync(HttpResponse response, int statusCode, string contentType, string body,
        CancellationToken cancellationToken)
    {
        response.StatusCode = statusCode;
        response.ContentType = contentType;
        await response.WriteAsync(body, cancellationToken);
    }

    /// <summary>
    /// 把一个流原样搬到客户端，每块都冲出去
    /// </summary>
    /// <param name="response">响应对象</param>
    /// <param name="source">上游响应体流</param>
    /// <param name="cancellationToken">取消令牌</param>
    public static async Task CopyStreamAsync(HttpResponse response, Stream source, CancellationToken cancellationToken)
    {
        var buffer = ArrayPool<byte>.Shared.Rent(16 * 1024);
        try
        {
            int read;
            while ((read = await source.ReadAsync(buffer, cancellationToken)) > 0)
            {
                await response.Body.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
                await response.Body.FlushAsync(cancellationToken);
            }
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(buffer);
        }
    }
}
