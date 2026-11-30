using System.Text.Json.Nodes;
using BrainrotApi.MockAi.Service;
using Microsoft.AspNetCore.Mvc;

namespace BrainrotApi.MockAi.Controller;

/// <summary>
///     Gemini 接口：<c>POST /v1beta/models/{model}:streamGenerateContent</c>
/// </summary>
/// <remarks>
///     这家的协议差异最容易被忽略：
///     <list type="bullet">
///         <item>方法是**写在 URL 里**的（<c>:streamGenerateContent</c>），不是从请求体里选；</item>
///         <item>没有 <c>event:</c> 行，也没有任何结束哨兵，流结束就是连接结束；</item>
///         <item>正文埋在 <c>candidates[0].content.parts[].text</c>，可能是多个 part；</item>
///         <item><c>usageMetadata</c> **每帧都有，而且是累计值**，不是增量——取最后一帧即可。</item>
///     </list>
///     <para>
///         路由用 catch-all 承接，因为 <c>{model}:streamGenerateContent</c> 里的冒号在 ASP.NET Core
///         的路由模板里是「约束」分隔符，按常规写法会被解析成约束而不是字面量。
///     </para>
/// </remarks>
[ApiController]
[Route("v1beta/models/{*path}")]
public class GeminiController(IHttpContextAccessor httpContextAccessor)
{
    /// <summary>
    ///     生成内容，按 URL 里的方法区分流式与非流式
    /// </summary>
    /// <param name="path">形如 <c>model:streamGenerateContent</c> 的剩余路径</param>
    /// <param name="body">上游格式请求体</param>
    /// <returns>响应写完即完成</returns>
    [HttpPost]
    public async Task GenerateAsync(string path, [FromBody] JsonNode? body)
    {
        var http = httpContextAccessor.HttpContext
                   ?? throw new InvalidOperationException("当前请求没有 HttpContext。");

        var cancellationToken = http.RequestAborted;

        var separator = path.LastIndexOf(':');
        var model = separator > 0 ? path[..separator] : path;
        var method = separator > 0 ? path[(separator + 1)..] : "generateContent";

        var promptTokens = DemoArticle.EstimateTokens(body?.ToJsonString() ?? string.Empty);
        var completionTokens = DemoArticle.EstimateTokens(DemoArticle.Text);

        if (!string.Equals(method, "streamGenerateContent", StringComparison.Ordinal))
        {
            await SseWriter.WriteJsonAsync(http.Response,
                Whole(model, promptTokens, completionTokens).ToJsonString(MockJson.Options),
                cancellationToken);
            return;
        }

        await SseWriter.StartAsync(http.Response, cancellationToken);

        var emitted = 0;
        foreach (var piece in DemoArticle.Slice())
        {
            await Task.Delay(DemoArticle.FrameDelay, cancellationToken);
            emitted += DemoArticle.EstimateTokens(piece);

            await FrameAsync(http.Response, piece, null, model, promptTokens, emitted, cancellationToken);
        }

        // 收尾帧：finishReason 出现即表示生成结束，之后再无可认的标记
        await FrameAsync(http.Response, null, "STOP", model, promptTokens, completionTokens, cancellationToken);
    }

    /// <summary>
    ///     写一帧
    /// </summary>
    /// <param name="response">响应对象</param>
    /// <param name="text">本帧文本，为 null 时只带结束原因</param>
    /// <param name="finishReason">结束原因，未结束时为 null</param>
    /// <param name="model">模型名</param>
    /// <param name="promptTokens">输入用量</param>
    /// <param name="completionTokens">当前累计输出用量</param>
    /// <param name="cancellationToken">取消令牌</param>
    private static Task FrameAsync(HttpResponse response, string? text, string? finishReason, string model,
        int promptTokens, int completionTokens, CancellationToken cancellationToken)
    {
        var candidate = new JsonObject
        {
            ["index"] = 0,
            ["content"] = new JsonObject
            {
                ["role"] = "model",
                ["parts"] = text is null
                    ? new JsonArray()
                    : new JsonArray(new JsonObject { ["text"] = text })
            }
        };

        if (finishReason is not null) candidate["finishReason"] = finishReason;

        var frame = new JsonObject
        {
            ["candidates"] = new JsonArray(candidate),
            // 累计值：每帧都重发一遍完整统计
            ["usageMetadata"] = new JsonObject
            {
                ["promptTokenCount"] = promptTokens,
                ["candidatesTokenCount"] = completionTokens,
                ["totalTokenCount"] = promptTokens + completionTokens
            },
            ["modelVersion"] = model
        };

        return SseWriter.WriteAsync(response, null, frame.ToJsonString(MockJson.Options), cancellationToken);
    }

    /// <summary>
    ///     非流式的完整响应
    /// </summary>
    /// <param name="model">模型名</param>
    /// <param name="promptTokens">输入用量</param>
    /// <param name="completionTokens">输出用量</param>
    /// <returns>上游格式的响应体</returns>
    private static JsonObject Whole(string model, int promptTokens, int completionTokens)
    {
        return new JsonObject
        {
            ["candidates"] = new JsonArray(new JsonObject
            {
                ["index"] = 0,
                ["content"] = new JsonObject
                {
                    ["role"] = "model",
                    ["parts"] = new JsonArray(new JsonObject { ["text"] = DemoArticle.Text })
                },
                ["finishReason"] = "STOP"
            }),
            ["usageMetadata"] = new JsonObject
            {
                ["promptTokenCount"] = promptTokens,
                ["candidatesTokenCount"] = completionTokens,
                ["totalTokenCount"] = promptTokens + completionTokens
            },
            ["modelVersion"] = model
        };
    }
}
