using System.Text.Json;
using BrainrotApi.Core.Object.DataTransfer.Chat;
using BrainrotApi.MockAi.Service;
using Microsoft.AspNetCore.Mvc;

namespace BrainrotApi.MockAi.Controller;

/// <summary>
///     OpenAI 新接口：<c>POST /v1/responses</c>
/// </summary>
/// <remarks>
///     没有 <c>[DONE]</c> 哨兵，结束靠 <c>response.completed</c> 事件；每帧都带 <c>event:</c> 行。
///     流式事件用匿名对象拼，因为它们不是「响应体」而是协议外壳；
///     非流式的响应体走 <see cref="ChatGptNewResponse" />。
///     <para>
///         <c>fail_after = N</c> 时在输出 N 帧正文之后走 <c>event: error</c>，
///         始终不发 <c>response.completed</c>——客户端据此判断这一轮没有正常结束。
///     </para>
/// </remarks>
[ApiController]
[Route("v1/responses")]
public class OpenAiNewController(IHttpContextAccessor httpContextAccessor)
{
    /// <summary>
    ///     创建一次响应
    /// </summary>
    /// <param name="body">上游格式请求</param>
    /// <returns>响应写完即完成</returns>
    [HttpPost]
    public async Task ResponsesAsync([FromBody] ChatGptNewRequest body)
    {
        var http = httpContextAccessor.HttpContext
                   ?? throw new InvalidOperationException("当前请求没有 HttpContext。");

        var cancellationToken = http.RequestAborted;
        var responseId = $"resp_mock_{Guid.NewGuid():N}";
        var messageId = $"msg_mock_{Guid.NewGuid():N}";
        var inputTokens = DemoArticle.EstimateTokens(body.Input?.ToJsonString() ?? string.Empty);
        var outputTokens = DemoArticle.EstimateTokens(DemoArticle.Text);

        if (!body.Stream)
        {
            // 非流式没有「中途」可言：要注入失败就在写出任何字节之前整块报错
            if (MockFailure.ShouldFail(body.FailAfter, 0))
            {
                await WriteJsonErrorAsync(http.Response, cancellationToken);
                return;
            }

            await SseWriter.WriteJsonAsync(http.Response, JsonSerializer.Serialize(new ChatGptNewResponse
            {
                Id = responseId,
                CreatedAt = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
                Model = body.Model,
                Output =
                [
                    new ChatGptNewOutput
                    {
                        Id = messageId,
                        Content = [new ChatGptNewContent { Text = DemoArticle.Text }]
                    }
                ],
                Usage = new ChatGptNewUsage
                {
                    InputTokens = inputTokens,
                    OutputTokens = outputTokens,
                    TotalTokens = inputTokens + outputTokens
                }
            }, MockJson.Options), cancellationToken);
            return;
        }

        await SseWriter.StartAsync(http.Response, cancellationToken);

        await EventAsync(http.Response, "response.created", new
        {
            type = "response.created",
            response = new
            {
                id = responseId,
                @object = "response",
                created_at = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
                model = body.Model,
                status = "in_progress"
            }
        }, cancellationToken);

        await EventAsync(http.Response, "response.output_item.added", new
        {
            type = "response.output_item.added",
            output_index = 0,
            item = new { id = messageId, type = "message", role = "assistant", content = Array.Empty<object>() }
        }, cancellationToken);

        var emitted = 0;
        foreach (var piece in DemoArticle.Slice())
        {
            await Task.Delay(DemoArticle.FrameDelay, cancellationToken);

            if (MockFailure.ShouldFail(body.FailAfter, emitted))
            {
                await EventAsync(http.Response, "error", new
                {
                    type = "error",
                    code = "server_error",
                    message = MockError.NextMessage()
                }, cancellationToken);
                return;
            }

            emitted++;
            await EventAsync(http.Response, "response.output_text.delta", new
            {
                type = "response.output_text.delta",
                item_id = messageId,
                output_index = 0,
                content_index = 0,
                delta = piece
            }, cancellationToken);
        }

        await EventAsync(http.Response, "response.output_text.done", new
        {
            type = "response.output_text.done",
            item_id = messageId,
            output_index = 0,
            content_index = 0,
            text = DemoArticle.Text
        }, cancellationToken);

        await EventAsync(http.Response, "response.completed", new
        {
            type = "response.completed",
            response = new
            {
                id = responseId,
                @object = "response",
                model = body.Model,
                status = "completed",
                usage = new
                {
                    input_tokens = inputTokens,
                    output_tokens = outputTokens,
                    total_tokens = inputTokens + outputTokens
                }
            }
        }, cancellationToken);
    }

    /// <summary>
    ///     写一个整块的 500 错误，用于非流式分支的失败注入
    /// </summary>
    /// <param name="response">响应对象</param>
    /// <param name="cancellationToken">取消令牌</param>
    private static Task WriteJsonErrorAsync(HttpResponse response, CancellationToken cancellationToken)
    {
        var body = new
        {
            error = new
            {
                message = MockError.NextMessage(),
                type = "server_error",
                code = "upstream_error"
            }
        };

        return SseWriter.WriteJsonAsync(response, StatusCodes.Status500InternalServerError,
            JsonSerializer.Serialize(body, MockJson.Options), cancellationToken);
    }

    /// <summary>
    ///     写一个带类型的事件帧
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
