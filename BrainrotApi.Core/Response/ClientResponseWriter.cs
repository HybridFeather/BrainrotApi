using System.Buffers;
using System.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;

namespace BrainrotApi.Core.Response;

/// <summary>
///     面向客户端的响应写出工具，只管 HTTP 传输层
/// </summary>
/// <remarks>
///     两个宿主都要往客户端写东西：网关写转发结果，模拟上游写四条假协议。
///     「设哪些头、什么时候关缓冲、什么时候 flush」是共通的，收在这里，各写一份只会越写越不一致。
///     <para>
///         它不认识 OpenAI / Claude / Gemini 的任何形状——帧里的 JSON 由调用方负责，
///         本类只保证这些字节按 SSE 规则落到连接上。
///     </para>
///     <para>
///         无状态，全部静态方法，与 <c>JsonSetup</c>、<c>PasswordHasher</c> 属同一类工具。
///     </para>
/// </remarks>
public static class ClientResponseWriter
{
    /// <summary>
    ///     SSE 的 Content-Type
    /// </summary>
    public const string SseContentType = "text/event-stream; charset=utf-8";

    /// <summary>
    ///     JSON 的 Content-Type
    /// </summary>
    public const string JsonContentType = "application/json; charset=utf-8";

    /// <summary>
    ///     切到 SSE：设状态码与响应头，关掉输出缓冲，并把头先推给客户端
    /// </summary>
    /// <param name="response">响应对象</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <remarks>
    ///     两个头缺一不可：<c>Cache-Control: no-cache</c> 挡住中间层缓存，
    ///     <c>X-Accel-Buffering: no</c> 挡住 nginx 的响应缓冲——少了它，SSE 会被攒成一坨再发，
    ///     客户端看起来就是「等了很久然后一次性刷出来」。
    /// </remarks>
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
    ///     写一帧 SSE 并立刻冲出去
    /// </summary>
    /// <param name="response">响应对象</param>
    /// <param name="eventName">事件名，为 null 时不写 <c>event:</c> 行</param>
    /// <param name="json">帧内容，已经是 JSON 文本</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <remarks>
    ///     每帧都 flush 是流式的关键：攒着不发等于把流变成了非流式。
    /// </remarks>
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
    ///     写 OpenAI 老接口的结束哨兵
    /// </summary>
    /// <param name="response">响应对象</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <remarks>
    ///     <c>[DONE]</c> 不是 JSON，也不是 SSE 规范的一部分，是 OpenAI 自己在应用层定的收尾约定。
    ///     只有老接口发它；新接口用 <c>response.completed</c> 事件收尾。
    /// </remarks>
    public static async Task WriteDoneAsync(HttpResponse response, CancellationToken cancellationToken)
    {
        await response.WriteAsync("data: [DONE]\n\n", cancellationToken);
        await response.Body.FlushAsync(cancellationToken);
    }

    /// <summary>
    ///     写一个完整的 JSON 响应
    /// </summary>
    /// <param name="response">响应对象</param>
    /// <param name="json">响应体</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>写出的任务</returns>
    public static Task WriteJsonAsync(HttpResponse response, string json, CancellationToken cancellationToken)
        => WriteJsonAsync(response, StatusCodes.Status200OK, json, cancellationToken);

    /// <summary>
    ///     用指定状态码写一个完整的 JSON 响应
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
    ///     用指定的状态码与 Content-Type 写一段文本
    /// </summary>
    /// <param name="response">响应对象</param>
    /// <param name="statusCode">HTTP 状态码</param>
    /// <param name="contentType">内容类型</param>
    /// <param name="body">响应体</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>写出的任务</returns>
    /// <remarks>
    ///     透传上游错误时用得上：上游的 Content-Type 不一定是 JSON，照抄比猜安全。
    /// </remarks>
    public static async Task WriteBodyAsync(HttpResponse response, int statusCode, string contentType, string body,
        CancellationToken cancellationToken)
    {
        response.StatusCode = statusCode;
        response.ContentType = contentType;
        await response.WriteAsync(body, cancellationToken);
    }

    /// <summary>
    ///     把一个流原样搬到客户端，每块都冲出去
    /// </summary>
    /// <param name="response">响应对象</param>
    /// <param name="source">上游响应体流</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <remarks>
    ///     同格式透传走这里：只搬字节，不解析、不重建，上游写什么客户端就收到什么。
    /// </remarks>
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
