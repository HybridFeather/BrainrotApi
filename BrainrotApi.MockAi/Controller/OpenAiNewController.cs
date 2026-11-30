using System.Text.Json.Nodes;
using BrainrotApi.MockAi.Service;
using Microsoft.AspNetCore.Mvc;

namespace BrainrotApi.MockAi.Controller;

/// <summary>
///     OpenAI 新接口：<c>POST /v1/responses</c>
/// </summary>
/// <remarks>
///     与老接口的差别是根本性的：
///     <list type="bullet">
///         <item>没有 <c>[DONE]</c> 哨兵，结束靠一个 <c>response.completed</c> 事件，然后关闭连接；</item>
///         <item>每一帧都带 <c>event:</c> 行，事件名同时写进 JSON 的 <c>type</c> 字段；</item>
///         <item>内容包在 <c>response.output_text.delta</c> 里，字段名是 <c>delta</c>；</item>
///         <item>用量叫 <c>input_tokens</c> / <c>output_tokens</c>，不是 <c>prompt_tokens</c>。</item>
///     </list>
///     <para>
///         所以客户端不能靠「字符串等于 <c>[DONE]</c>」判断结束，得看事件类型。
///         这也是为什么同一个网关要同时兼容新旧两套。
///     </para>
/// </remarks>
[ApiController]
[Route("v1/responses")]
public class OpenAiNewController(IHttpContextAccessor httpContextAccessor)
{
    /// <summary>
    ///     创建一次响应
    /// </summary>
    /// <param name="body">上游格式请求体</param>
    /// <returns>响应写完即完成</returns>
    [HttpPost]
    public async Task ResponsesAsync([FromBody] JsonNode? body)
    {
        var http = httpContextAccessor.HttpContext
                   ?? throw new InvalidOperationException("当前请求没有 HttpContext。");

        var cancellationToken = http.RequestAborted;
        var model = body?["model"]?.GetValue<string>() ?? "mock-openai-new";
        var stream = body?["stream"]?.GetValue<bool>() ?? false;

        var responseId = $"resp_mock_{Guid.NewGuid():N}";
        var messageId = $"msg_mock_{Guid.NewGuid():N}";
        var createdAt = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        var inputTokens = DemoArticle.EstimateTokens(body?.ToJsonString() ?? string.Empty);
        var outputTokens = DemoArticle.EstimateTokens(DemoArticle.Text);

        if (!stream)
        {
            await SseWriter.WriteJsonAsync(http.Response,
                Whole(responseId, messageId, createdAt, model, inputTokens, outputTokens).ToJsonString(MockJson.Options),
                cancellationToken);
            return;
        }

        await SseWriter.StartAsync(http.Response, cancellationToken);

        await EventAsync(http.Response, "response.created", new JsonObject
        {
            ["type"] = "response.created",
            ["response"] = new JsonObject
            {
                ["id"] = responseId,
                ["object"] = "response",
                ["created_at"] = createdAt,
                ["model"] = model,
                ["status"] = "in_progress"
            }
        }, cancellationToken);

        await EventAsync(http.Response, "response.output_item.added", new JsonObject
        {
            ["type"] = "response.output_item.added",
            ["output_index"] = 0,
            ["item"] = new JsonObject
            {
                ["id"] = messageId,
                ["type"] = "message",
                ["role"] = "assistant",
                ["content"] = new JsonArray()
            }
        }, cancellationToken);

        await EventAsync(http.Response, "response.content_part.added", new JsonObject
        {
            ["type"] = "response.content_part.added",
            ["item_id"] = messageId,
            ["output_index"] = 0,
            ["content_index"] = 0,
            ["part"] = new JsonObject { ["type"] = "output_text", ["text"] = string.Empty }
        }, cancellationToken);

        foreach (var piece in DemoArticle.Slice())
        {
            await Task.Delay(DemoArticle.FrameDelay, cancellationToken);

            await EventAsync(http.Response, "response.output_text.delta", new JsonObject
            {
                ["type"] = "response.output_text.delta",
                ["item_id"] = messageId,
                ["output_index"] = 0,
                ["content_index"] = 0,
                ["delta"] = piece
            }, cancellationToken);
        }

        await EventAsync(http.Response, "response.output_text.done", new JsonObject
        {
            ["type"] = "response.output_text.done",
            ["item_id"] = messageId,
            ["output_index"] = 0,
            ["content_index"] = 0,
            ["text"] = DemoArticle.Text
        }, cancellationToken);

        await EventAsync(http.Response, "response.completed", new JsonObject
        {
            ["type"] = "response.completed",
            ["response"] = new JsonObject
            {
                ["id"] = responseId,
                ["object"] = "response",
                ["created_at"] = createdAt,
                ["model"] = model,
                ["status"] = "completed",
                ["usage"] = new JsonObject
                {
                    ["input_tokens"] = inputTokens,
                    ["output_tokens"] = outputTokens,
                    ["total_tokens"] = inputTokens + outputTokens
                }
            }
        }, cancellationToken);
    }

    /// <summary>
    ///     写一个带类型的事件帧
    /// </summary>
    /// <param name="response">响应对象</param>
    /// <param name="eventName">事件名，与 JSON 里的 <c>type</c> 一致</param>
    /// <param name="payload">事件体</param>
    /// <param name="cancellationToken">取消令牌</param>
    private static Task EventAsync(HttpResponse response, string eventName, JsonObject payload,
        CancellationToken cancellationToken)
        => SseWriter.WriteAsync(response, eventName, payload.ToJsonString(MockJson.Options), cancellationToken);

    /// <summary>
    ///     非流式的完整响应
    /// </summary>
    /// <param name="responseId">响应标识</param>
    /// <param name="messageId">消息标识</param>
    /// <param name="createdAt">创建时间</param>
    /// <param name="model">模型名</param>
    /// <param name="inputTokens">输入用量</param>
    /// <param name="outputTokens">输出用量</param>
    /// <returns>上游格式的响应体</returns>
    private static JsonObject Whole(string responseId, string messageId, long createdAt, string model,
        int inputTokens, int outputTokens)
    {
        return new JsonObject
        {
            ["id"] = responseId,
            ["object"] = "response",
            ["created_at"] = createdAt,
            ["model"] = model,
            ["status"] = "completed",
            // 正文不在顶层的 text 里，而是埋在一个多层嵌套的 output 数组里
            ["output"] = new JsonArray(new JsonObject
            {
                ["id"] = messageId,
                ["type"] = "message",
                ["role"] = "assistant",
                ["content"] = new JsonArray(new JsonObject
                {
                    ["type"] = "output_text",
                    ["text"] = DemoArticle.Text
                })
            }),
            ["usage"] = new JsonObject
            {
                ["input_tokens"] = inputTokens,
                ["output_tokens"] = outputTokens,
                ["total_tokens"] = inputTokens + outputTokens
            }
        };
    }
}
