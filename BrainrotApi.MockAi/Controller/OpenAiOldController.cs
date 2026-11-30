using System.Text.Json.Nodes;
using BrainrotApi.MockAi.Service;
using Microsoft.AspNetCore.Mvc;

namespace BrainrotApi.MockAi.Controller;

/// <summary>
///     OpenAI 老接口：<c>POST /v1/chat/completions</c>
/// </summary>
/// <remarks>
///     现实里这个形状是：
///     每帧一个 <c>object: "chat.completion.chunk"</c> 的小对象，内容放在 <c>choices[0].delta</c>，
///     每帧之间是**增量**而不是累积文本；流结束发一个字面量 <c>data: [DONE]</c>（不是 JSON）。
///     <para>
///         <c>usage</c> 默认**不发**。只有请求里带 <c>stream_options.include_usage = true</c> 时，
///         才会在 <c>[DONE]</c> 之前补一帧 <c>choices</c> 为空数组、带 <c>usage</c> 的统计帧。
///         网关要做计费就得自己把这个开关补上。
///     </para>
/// </remarks>
[ApiController]
[Route("v1/chat/completions")]
public class OpenAiOldController(IHttpContextAccessor httpContextAccessor)
{
    /// <summary>
    ///     创建一次对话补全
    /// </summary>
    /// <param name="body">上游格式请求体</param>
    /// <returns>响应写完即完成</returns>
    [HttpPost]
    public async Task CompletionsAsync([FromBody] JsonNode? body)
    {
        var http = httpContextAccessor.HttpContext
                   ?? throw new InvalidOperationException("当前请求没有 HttpContext。");

        var cancellationToken = http.RequestAborted;
        var model = body?["model"]?.GetValue<string>() ?? "mock-openai-old";
        var stream = body?["stream"]?.GetValue<bool>() ?? false;
        var includeUsage = body?["stream_options"]?["include_usage"]?.GetValue<bool>() ?? false;

        var id = $"chatcmpl-mock-{Guid.NewGuid():N}";
        var created = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        var promptTokens = DemoArticle.EstimateTokens(body?.ToJsonString() ?? string.Empty);
        var completionTokens = DemoArticle.EstimateTokens(DemoArticle.Text);

        if (!stream)
        {
            await SseWriter.WriteJsonAsync(http.Response,
                Whole(id, created, model, promptTokens, completionTokens).ToJsonString(MockJson.Options),
                cancellationToken);
            return;
        }

        await SseWriter.StartAsync(http.Response, cancellationToken);

        // 首帧只带 role
        await FrameAsync(http.Response, id, created, model,
            new JsonObject { ["role"] = "assistant", ["content"] = string.Empty }, null, cancellationToken);

        foreach (var piece in DemoArticle.Slice())
        {
            await Task.Delay(DemoArticle.FrameDelay, cancellationToken);
            await FrameAsync(http.Response, id, created, model,
                new JsonObject { ["content"] = piece }, null, cancellationToken);
        }

        // 末帧 delta 为空对象，结束原因放在 finish_reason
        await FrameAsync(http.Response, id, created, model, new JsonObject(), "stop", cancellationToken);

        if (includeUsage)
            await FrameAsync(http.Response, id, created, model, null, null, cancellationToken,
                new JsonObject
                {
                    ["prompt_tokens"] = promptTokens,
                    ["completion_tokens"] = completionTokens,
                    ["total_tokens"] = promptTokens + completionTokens
                });

        await SseWriter.WriteDoneAsync(http.Response, cancellationToken);
    }

    /// <summary>
    ///     写一帧 <c>chat.completion.chunk</c>
    /// </summary>
    /// <param name="response">响应对象</param>
    /// <param name="id">响应标识</param>
    /// <param name="created">创建时间</param>
    /// <param name="model">模型名</param>
    /// <param name="delta">增量内容；为 null 时写空 choices（统计帧）</param>
    /// <param name="finishReason">结束原因</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <param name="usage">统计帧的用量，非 null 时 choices 为空数组</param>
    private static Task FrameAsync(HttpResponse response, string id, long created, string model,
        JsonObject? delta, string? finishReason, CancellationToken cancellationToken, JsonObject? usage = null)
    {
        var chunk = new JsonObject
        {
            ["id"] = id,
            ["object"] = "chat.completion.chunk",
            ["created"] = created,
            ["model"] = model,
            ["choices"] = delta is null
                ? new JsonArray()
                : new JsonArray(new JsonObject
                {
                    ["index"] = 0,
                    ["delta"] = delta,
                    ["finish_reason"] = finishReason
                })
        };

        if (usage is not null) chunk["usage"] = usage;

        return SseWriter.WriteAsync(response, null, chunk.ToJsonString(MockJson.Options), cancellationToken);
    }

    /// <summary>
    ///     非流式的完整响应
    /// </summary>
    /// <param name="id">响应标识</param>
    /// <param name="created">创建时间</param>
    /// <param name="model">模型名</param>
    /// <param name="promptTokens">输入用量</param>
    /// <param name="completionTokens">输出用量</param>
    /// <returns>上游格式的响应体</returns>
    private static JsonObject Whole(string id, long created, string model, int promptTokens, int completionTokens)
    {
        return new JsonObject
        {
            ["id"] = id,
            ["object"] = "chat.completion",
            ["created"] = created,
            ["model"] = model,
            ["choices"] = new JsonArray(new JsonObject
            {
                ["index"] = 0,
                ["message"] = new JsonObject
                {
                    ["role"] = "assistant",
                    ["content"] = DemoArticle.Text
                },
                ["finish_reason"] = "stop"
            }),
            ["usage"] = new JsonObject
            {
                ["prompt_tokens"] = promptTokens,
                ["completion_tokens"] = completionTokens,
                ["total_tokens"] = promptTokens + completionTokens
            }
        };
    }
}
