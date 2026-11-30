using System.Text.Json.Nodes;
using BrainrotApi.MockAi.Service;
using Microsoft.AspNetCore.Mvc;

namespace BrainrotApi.MockAi.Controller;

/// <summary>
///     Claude Messages 接口：<c>POST /v1/messages</c>
/// </summary>
/// <remarks>
///     协议结构与 OpenAI 两家都不同：
///     <list type="bullet">
///         <item>每个事件都有名字（<c>message_start</c>、<c>content_block_delta</c>…），名字只写在 <c>event:</c> 行里，</item>
///         <item>用量分成两半——输入侧在 <c>message_start</c> 给，输出侧在 <c>message_delta</c> 才给，</item>
///         <item>结束原因叫 <c>stop_reason</c>，取值是 <c>end_turn</c> / <c>max_tokens</c>，不叫 <c>finish_reason</c> / <c>stop</c>，</item>
///         <item>中间还会插 <c>ping</c> 心跳，客户端必须能忽略不认识的事件。</item>
///     </list>
///     <para>
///         真实接口要求 <c>x-api-key</c> 与 <c>anthropic-version</c> 两个头，这里不校验——模拟器只关心响应形状。
///     </para>
/// </remarks>
[ApiController]
[Route("v1/messages")]
public class ClaudeController(IHttpContextAccessor httpContextAccessor)
{
    /// <summary>
    ///     创建一条消息
    /// </summary>
    /// <param name="body">上游格式请求体</param>
    /// <returns>响应写完即完成</returns>
    [HttpPost]
    public async Task MessagesAsync([FromBody] JsonNode? body)
    {
        var http = httpContextAccessor.HttpContext
                   ?? throw new InvalidOperationException("当前请求没有 HttpContext。");

        var cancellationToken = http.RequestAborted;
        var model = body?["model"]?.GetValue<string>() ?? "mock-claude";
        var stream = body?["stream"]?.GetValue<bool>() ?? false;

        var messageId = $"msg_mock_{Guid.NewGuid():N}";
        var inputTokens = DemoArticle.EstimateTokens(body?.ToJsonString() ?? string.Empty);
        var outputTokens = DemoArticle.EstimateTokens(DemoArticle.Text);

        if (!stream)
        {
            await SseWriter.WriteJsonAsync(http.Response,
                Whole(messageId, model, inputTokens, outputTokens).ToJsonString(MockJson.Options),
                cancellationToken);
            return;
        }

        await SseWriter.StartAsync(http.Response, cancellationToken);

        // 输入侧用量在这一帧就给全了，输出侧只给了个起始值
        await EventAsync(http.Response, "message_start", new JsonObject
        {
            ["type"] = "message_start",
            ["message"] = new JsonObject
            {
                ["id"] = messageId,
                ["type"] = "message",
                ["role"] = "assistant",
                ["model"] = model,
                ["content"] = new JsonArray(),
                ["stop_reason"] = null,
                ["stop_sequence"] = null,
                ["usage"] = new JsonObject { ["input_tokens"] = inputTokens, ["output_tokens"] = 1 }
            }
        }, cancellationToken);

        await EventAsync(http.Response, "content_block_start", new JsonObject
        {
            ["type"] = "content_block_start",
            ["index"] = 0,
            ["content_block"] = new JsonObject { ["type"] = "text", ["text"] = string.Empty }
        }, cancellationToken);

        // 心跳：真实接口会隔一段时间发一次，用来撑住空闲连接
        await EventAsync(http.Response, "ping", new JsonObject { ["type"] = "ping" }, cancellationToken);

        foreach (var piece in DemoArticle.Slice())
        {
            await Task.Delay(DemoArticle.FrameDelay, cancellationToken);

            await EventAsync(http.Response, "content_block_delta", new JsonObject
            {
                ["type"] = "content_block_delta",
                ["index"] = 0,
                ["delta"] = new JsonObject { ["type"] = "text_delta", ["text"] = piece }
            }, cancellationToken);
        }

        await EventAsync(http.Response, "content_block_stop", new JsonObject
        {
            ["type"] = "content_block_stop",
            ["index"] = 0
        }, cancellationToken);

        // 输出侧用量在这里补齐
        await EventAsync(http.Response, "message_delta", new JsonObject
        {
            ["type"] = "message_delta",
            ["delta"] = new JsonObject { ["stop_reason"] = "end_turn", ["stop_sequence"] = null },
            ["usage"] = new JsonObject { ["output_tokens"] = outputTokens }
        }, cancellationToken);

        // 没有 [DONE]，收尾靠这个事件
        await EventAsync(http.Response, "message_stop", new JsonObject { ["type"] = "message_stop" },
            cancellationToken);
    }

    /// <summary>
    ///     写一个具名事件帧
    /// </summary>
    /// <param name="response">响应对象</param>
    /// <param name="eventName">事件名</param>
    /// <param name="payload">事件体</param>
    /// <param name="cancellationToken">取消令牌</param>
    private static Task EventAsync(HttpResponse response, string eventName, JsonObject payload,
        CancellationToken cancellationToken)
        => SseWriter.WriteAsync(response, eventName, payload.ToJsonString(MockJson.Options), cancellationToken);

    /// <summary>
    ///     非流式的完整响应
    /// </summary>
    /// <param name="messageId">消息标识</param>
    /// <param name="model">模型名</param>
    /// <param name="inputTokens">输入用量</param>
    /// <param name="outputTokens">输出用量</param>
    /// <returns>上游格式的响应体</returns>
    private static JsonObject Whole(string messageId, string model, int inputTokens, int outputTokens)
    {
        return new JsonObject
        {
            ["id"] = messageId,
            ["type"] = "message",
            ["role"] = "assistant",
            ["model"] = model,
            // 正文是 content 数组里的一个 text 块，不是单个字符串字段
            ["content"] = new JsonArray(new JsonObject
            {
                ["type"] = "text",
                ["text"] = DemoArticle.Text
            }),
            ["stop_reason"] = "end_turn",
            ["stop_sequence"] = null,
            ["usage"] = new JsonObject
            {
                ["input_tokens"] = inputTokens,
                ["output_tokens"] = outputTokens
            }
        };
    }
}
