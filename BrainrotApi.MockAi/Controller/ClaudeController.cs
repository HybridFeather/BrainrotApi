using System.Text.Json;
using BrainrotApi.Core.Object.DataTransfer.Chat;
using BrainrotApi.MockAi.Service;
using Microsoft.AspNetCore.Mvc;

namespace BrainrotApi.MockAi.Controller;

/// <summary>
///     Claude Messages 接口：<c>POST /v1/messages</c>
/// </summary>
/// <remarks>
///     用量分两半：输入侧在 <c>message_start</c>，输出侧在 <c>message_delta</c>；
///     结束原因叫 <c>stop_reason</c>；中间会插 <c>ping</c> 心跳。
///     <para>
///         <b>鉴权头是强制校验的</b>，缺了按官方给 401 / 400。这是刻意的：
///         mock 若宽容地接受无头请求，网关漏带 <c>anthropic-version</c> 这种错误就永远测不出来。
///     </para>
///     <para>
///         <c>fail_after = N</c> 时在输出 N 帧正文之后报错，走
///         <c>event: error</c> + <c>{"type":"error","error":{...}}</c>，
///         这是 Claude 官方的流内错误形状，与 OpenAI 的 <c>{"error":{...}}</c> 不同。
///     </para>
/// </remarks>
[ApiController]
[Route("v1/messages")]
public class ClaudeController(IHttpContextAccessor httpContextAccessor)
{
    /// <summary>
    ///     官方要求的 API 版本头，缺失时直接 400
    /// </summary>
    private const string RequiredVersionHeader = "anthropic-version";

    /// <summary>
    ///     Claude 用 529 表示上游过载，ASP.NET Core 的 <c>StatusCodes</c> 没有这个常量
    /// </summary>
    private const int OverloadedStatus = 529;

    /// <summary>
    ///     创建一条消息
    /// </summary>
    /// <param name="body">上游格式请求</param>
    /// <returns>响应写完即完成</returns>
    [HttpPost]
    public async Task MessagesAsync([FromBody] ClaudeChatRequest body)
    {
        var http = httpContextAccessor.HttpContext
                   ?? throw new InvalidOperationException("当前请求没有 HttpContext。");

        var cancellationToken = http.RequestAborted;

        if (!await PassesAuthAsync(http, cancellationToken)) return;

        var messageId = $"msg_mock_{Guid.NewGuid():N}";
        var inputTokens = DemoArticle.EstimateTokens(JsonSerializer.Serialize(body.Messages, MockJson.Options));
        var outputTokens = DemoArticle.EstimateTokens(DemoArticle.Text);

        // 非流式没有「中途」可言：要注入失败就在写出任何字节之前直接失败
        if (MockFailure.ShouldFail(body.FailAfter, 0))
        {
            await WriteErrorAsync(http.Response, OverloadedStatus, "overloaded_error",
                MockError.NextMessage(), cancellationToken);
            return;
        }

        if (!body.Stream)
        {
            await SseWriter.WriteJsonAsync(http.Response, JsonSerializer.Serialize(new ClaudeChatResponse
            {
                Id = messageId,
                Model = body.Model,
                Content = [new ClaudeChatContent { Text = DemoArticle.Text }],
                StopReason = "end_turn",
                // 官方即使没有命中停止序列也会显式给出 null，不是省略这个字段
                StopSequence = null,
                Usage = new ClaudeChatUsage { InputTokens = inputTokens, OutputTokens = outputTokens }
            }, MockJson.Options), cancellationToken);
            return;
        }

        await SseWriter.StartAsync(http.Response, cancellationToken);

        await EventAsync(http.Response, "message_start", new
        {
            type = "message_start",
            message = new
            {
                id = messageId,
                type = "message",
                role = "assistant",
                model = body.Model,
                content = Array.Empty<object>(),
                stop_reason = (string?)null,
                stop_sequence = (string?)null,
                usage = new { input_tokens = inputTokens, output_tokens = 1 }
            }
        }, cancellationToken);

        await EventAsync(http.Response, "content_block_start", new
        {
            type = "content_block_start",
            index = 0,
            content_block = new { type = "text", text = string.Empty }
        }, cancellationToken);

        await EventAsync(http.Response, "ping", new { type = "ping" }, cancellationToken);

        var emitted = 0;
        foreach (var piece in DemoArticle.Slice())
        {
            await Task.Delay(DemoArticle.FrameDelay, cancellationToken);

            if (MockFailure.ShouldFail(body.FailAfter, emitted))
            {
                await EventAsync(http.Response, "error", new
                {
                    type = "error",
                    error = new { type = "overloaded_error", message = MockError.NextMessage() }
                }, cancellationToken);
                return;
            }

            await EventAsync(http.Response, "content_block_delta", new
            {
                type = "content_block_delta",
                index = 0,
                delta = new { type = "text_delta", text = piece }
            }, cancellationToken);

            emitted++;
        }

        await EventAsync(http.Response, "content_block_stop", new { type = "content_block_stop", index = 0 },
            cancellationToken);

        await EventAsync(http.Response, "message_delta", new
        {
            type = "message_delta",
            delta = new { stop_reason = "end_turn", stop_sequence = (string?)null },
            usage = new { output_tokens = outputTokens }
        }, cancellationToken);

        await EventAsync(http.Response, "message_stop", new { type = "message_stop" }, cancellationToken);
    }

    /// <summary>
    ///     校验官方要求的两个请求头
    /// </summary>
    /// <param name="http">当前请求</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>通过返回 true；不通过时已经写好错误响应</returns>
    /// <remarks>
    ///     形状按官方：缺 <c>x-api-key</c> 是 401 <c>authentication_error</c>，
    ///     缺 <c>anthropic-version</c> 是 400 <c>invalid_request_error</c>。
    /// </remarks>
    private static async Task<bool> PassesAuthAsync(HttpContext http, CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(http.Request.Headers["x-api-key"]))
        {
            await WriteErrorAsync(http.Response, StatusCodes.Status401Unauthorized, "authentication_error",
                "x-api-key header is required", cancellationToken);
            return false;
        }

        if (string.IsNullOrEmpty(http.Request.Headers[RequiredVersionHeader]))
        {
            await WriteErrorAsync(http.Response, StatusCodes.Status400BadRequest, "invalid_request_error",
                "anthropic-version header is required", cancellationToken);
            return false;
        }

        return true;
    }

    /// <summary>
    ///     写一个非流式的 Claude 错误响应
    /// </summary>
    /// <param name="response">响应对象</param>
    /// <param name="statusCode">HTTP 状态码</param>
    /// <param name="errorType">错误类型</param>
    /// <param name="message">错误说明</param>
    /// <param name="cancellationToken">取消令牌</param>
    private static Task WriteErrorAsync(HttpResponse response, int statusCode, string errorType, string message,
        CancellationToken cancellationToken)
    {
        var body = new
        {
            type = "error",
            error = new { type = errorType, message }
        };

        return SseWriter.WriteJsonAsync(response, statusCode, JsonSerializer.Serialize(body, MockJson.Options),
            cancellationToken);
    }

    /// <summary>
    ///     写一个具名事件帧
    /// </summary>
    /// <param name="response">响应对象</param>
    /// <param name="eventName">事件名</param>
    /// <param name="payload">事件体</param>
    /// <param name="cancellationToken">取消令牌</param>
    private static Task EventAsync(HttpResponse response, string eventName, object payload,
        CancellationToken cancellationToken)
        => SseWriter.WriteAsync(response, eventName, JsonSerializer.Serialize(payload, MockJson.Options),
            cancellationToken);
}
