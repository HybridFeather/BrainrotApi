using System.Text.Json;
using BrainrotApi.Core.Object.DataTransfer.Chat;
using BrainrotApi.MockAi.Service;
using Microsoft.AspNetCore.Mvc;

namespace BrainrotApi.MockAi.Controller;

/// <summary>
///     Gemini 接口：<c>POST /v1beta/models/{model}:streamGenerateContent</c>
/// </summary>
/// <remarks>
///     方法写在 URL 里；没有 <c>event:</c> 行，也没有结束哨兵；<c>usageMetadata</c> 每帧都发且是累计值。
///     <para>
///         路由用 catch-all 承接，因为 <c>{model}:streamGenerateContent</c> 里的冒号在 ASP.NET Core
///         路由模板里是约束分隔符，按常规写法会被解析成约束。
///     </para>
///     <para>
///         <c>fail = true</c> 时报错走 <c>{"error":{"code":500,...,"status":"INTERNAL"}}</c>，与官方一致。
///     </para>
/// </remarks>
[ApiController]
[Route("v1beta/models/{*path}")]
public class GeminiController(IHttpContextAccessor httpContextAccessor)
{
    /// <summary>
    ///     勾选 fail 后每帧报错的概率
    /// </summary>
    private const double ErrorChance = 0.15;

    /// <summary>
    ///     生成内容，按 URL 里的方法区分流式与非流式
    /// </summary>
    /// <param name="path">形如 <c>model:streamGenerateContent</c> 的剩余路径</param>
    /// <param name="body">上游格式请求</param>
    /// <returns>响应写完即完成</returns>
    [HttpPost]
    public async Task GenerateAsync(string path, [FromBody] GeminiChatRequest body)
    {
        var http = httpContextAccessor.HttpContext
                   ?? throw new InvalidOperationException("当前请求没有 HttpContext。");

        var cancellationToken = http.RequestAborted;

        var separator = path.LastIndexOf(':');
        var model = separator > 0 ? path[..separator] : path;
        var method = separator > 0 ? path[(separator + 1)..] : "generateContent";

        var promptTokens = DemoArticle.EstimateTokens(JsonSerializer.Serialize(body.Contents, MockJson.Options));
        var completionTokens = DemoArticle.EstimateTokens(DemoArticle.Text);

        if (!string.Equals(method, "streamGenerateContent", StringComparison.Ordinal))
        {
            await SseWriter.WriteJsonAsync(http.Response, JsonSerializer.Serialize(new GeminiChatResponse
            {
                Candidates =
                [
                    new GeminiChatCandidate
                    {
                        Content = new GeminiChatContent
                        {
                            Role = "model",
                            Parts = [new GeminiChatPart { Text = DemoArticle.Text }]
                        },
                        FinishReason = "STOP"
                    }
                ],
                UsageMetadata = Usage(promptTokens, completionTokens),
                ModelVersion = model
            }, MockJson.Options), cancellationToken);
            return;
        }

        await SseWriter.StartAsync(http.Response, cancellationToken);

        var emitted = 0;
        foreach (var piece in DemoArticle.Slice())
        {
            await Task.Delay(DemoArticle.FrameDelay, cancellationToken);

            if (body.Fail && Random.Shared.NextDouble() < ErrorChance)
            {
                await SseWriter.WriteAsync(http.Response, null, JsonSerializer.Serialize(new
                {
                    error = new
                    {
                        code = 500,
                        message = MockError.NextMessage(),
                        status = "INTERNAL"
                    }
                }, MockJson.Options), cancellationToken);
                return;
            }

            emitted += DemoArticle.EstimateTokens(piece);
            await FrameAsync(http.Response, model, piece, null, promptTokens, emitted, cancellationToken);
        }

        await FrameAsync(http.Response, model, null, "STOP", promptTokens, completionTokens, cancellationToken);
    }

    /// <summary>
    ///     写一帧
    /// </summary>
    /// <param name="response">响应对象</param>
    /// <param name="model">模型名</param>
    /// <param name="text">本帧文本，为 null 时只带结束原因</param>
    /// <param name="finishReason">结束原因</param>
    /// <param name="promptTokens">输入用量</param>
    /// <param name="completionTokens">当前累计输出用量</param>
    /// <param name="cancellationToken">取消令牌</param>
    private static Task FrameAsync(HttpResponse response, string model, string? text, string? finishReason,
        int promptTokens, int completionTokens, CancellationToken cancellationToken)
    {
        var frame = new GeminiChatResponse
        {
            Candidates =
            [
                new GeminiChatCandidate
                {
                    Content = new GeminiChatContent
                    {
                        Role = "model",
                        Parts = text is null ? [] : [new GeminiChatPart { Text = text }]
                    },
                    FinishReason = finishReason
                }
            ],
            UsageMetadata = Usage(promptTokens, completionTokens),
            ModelVersion = model
        };

        return SseWriter.WriteAsync(response, null, JsonSerializer.Serialize(frame, MockJson.Options),
            cancellationToken);
    }

    /// <summary>
    ///     组装累计用量
    /// </summary>
    /// <param name="promptTokens">输入用量</param>
    /// <param name="completionTokens">输出用量</param>
    /// <returns>用量对象</returns>
    private static GeminiChatUsage Usage(int promptTokens, int completionTokens) => new()
    {
        PromptTokenCount = promptTokens,
        CandidatesTokenCount = completionTokens,
        TotalTokenCount = promptTokens + completionTokens
    };
}
