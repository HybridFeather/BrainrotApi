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
///         <c>fail = true</c> 时报错走 <c>event: error</c> + <c>{"type":"error","error":{...}}</c>，
///         这是 Claude 官方的流内错误形状，与 OpenAI 的 <c>{"error":{...}}</c> 不同。
///     </para>
/// </remarks>
[ApiController]
[Route("v1/messages")]
public class ClaudeController(IHttpContextAccessor httpContextAccessor)
{
    /// <summary>
    ///     勾选 fail 后每帧报错的概率
    /// </summary>
    private const double ErrorChance = 0.15;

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
        var messageId = $"msg_mock_{Guid.NewGuid():N}";
        var inputTokens = DemoArticle.EstimateTokens(JsonSerializer.Serialize(body.Messages, MockJson.Options));
        var outputTokens = DemoArticle.EstimateTokens(DemoArticle.Text);

        if (!body.Stream)
        {
            await SseWriter.WriteJsonAsync(http.Response, JsonSerializer.Serialize(new ClaudeChatResponse
            {
                Id = messageId,
                Model = body.Model,
                Content = [new ClaudeChatContent { Text = DemoArticle.Text }],
                StopReason = "end_turn",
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

        foreach (var piece in DemoArticle.Slice())
        {
            await Task.Delay(DemoArticle.FrameDelay, cancellationToken);

            if (body.Fail && Random.Shared.NextDouble() < ErrorChance)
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
