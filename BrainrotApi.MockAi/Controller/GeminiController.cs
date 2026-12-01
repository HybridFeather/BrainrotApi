using System.Text.Json;
using BrainrotApi.Core.Object.DataTransfer.Chat;
using BrainrotApi.MockAi.Service;
using Microsoft.AspNetCore.Mvc;

namespace BrainrotApi.MockAi.Controller;

/// <summary>
///     Gemini 接口：<c>POST /v1beta/models/{model}:tell</c>
/// </summary>
/// <remarks>
///     方法写在 URL 里；没有 <c>event:</c> 行，也没有结束哨兵；<c>usageMetadata</c> 每帧都发且是累计值。
///     <para>
///         路由用 catch-all 承接，因为 <c>{model}:streamGenerateContent</c> 里的冒号在 ASP.NET Core
///         路由模板里是约束分隔符，按常规写法会被解析成约束。
///     </para>
///     <para>
///         <b><c>alt=sse</c> 是流式的必要条件</b>：真实上游在 <c>streamGenerateContent</c> 不带
///         <c>?alt=sse</c> 时返回的是一个 **JSON 数组** <c>[{...},{...}]</c>，不是 SSE。
///         这里照做——否则网关漏带这个参数时 mock 依然吐 SSE，问题会一路带到生产。
///     </para>
///     <para>
///         <c>fail_after = N</c> 时在输出 N 帧之后报错，形状是 <c>{"error":{"code":500,...,"status":"INTERNAL"}}</c>。
///     </para>
/// </remarks>
[ApiController]
[Route("v1beta/models/{*path}")]
public class GeminiController(IHttpContextAccessor httpContextAccessor)
{
    /// <summary>
    ///     生成内容，按 URL 里的方法与 <c>alt</c> 参数区分返回形态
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

        // alt=sse 才走 SSE；否则按官方返回一个 JSON 数组，一次性写出
        var isStreaming = string.Equals(method, "streamGenerateContent", StringComparison.Ordinal);
        var wantsSse = isStreaming
                       && string.Equals(http.Request.Query["alt"], "sse", StringComparison.OrdinalIgnoreCase);

        // 非 SSE 的两条分支没有「中途」可言：要在第一帧之前就失败，就整块写一个 500
        if (!wantsSse && MockFailure.ShouldFail(body.FailAfter, 0))
        {
            await WriteJsonErrorAsync(http.Response, cancellationToken);
            return;
        }

        if (!isStreaming)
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

        if (!wantsSse)
        {
            await WriteBufferedStreamAsync(http.Response, model, promptTokens, completionTokens, body.FailAfter,
                cancellationToken);
            return;
        }

        await SseWriter.StartAsync(http.Response, cancellationToken);

        var emitted = 0;
        foreach (var piece in DemoArticle.Slice())
        {
            await Task.Delay(DemoArticle.FrameDelay, cancellationToken);

            if (MockFailure.ShouldFail(body.FailAfter, emitted))
            {
                await WriteStreamErrorAsync(http.Response, cancellationToken);
                return;
            }

            emitted++;
            var runningTokens = DemoArticle.EstimateTokens(piece) * emitted;
            await FrameAsync(http.Response, model, piece, null, promptTokens, runningTokens, cancellationToken);
        }

        await FrameAsync(http.Response, model, null, "STOP", promptTokens, completionTokens, cancellationToken);
    }

    /// <summary>
    ///     <c>streamGenerateContent</c> 不带 <c>alt=sse</c> 时的返回形态：一个 JSON 数组
    /// </summary>
    /// <param name="response">响应对象</param>
    /// <param name="model">模型名</param>
    /// <param name="promptTokens">输入用量</param>
    /// <param name="completionTokens">输出用量</param>
    /// <param name="failAfter">失败注入点</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <remarks>
    ///     官方在非 SSE 模式下把所有分片攒成一个数组一起返回，所以它可以带 <c>Content-Length</c>，
    ///     也**不会**边生成边到达。网关若把这当成流来解析，会拿到以 <c>[</c> 开头的内容而失败——
    ///     这正是这个分支存在的意义。
    /// </remarks>
    private static async Task WriteBufferedStreamAsync(HttpResponse response, string model, int promptTokens,
        int completionTokens, int? failAfter, CancellationToken cancellationToken)
    {
        var frames = new List<GeminiChatResponse>();
        var emitted = 0;

        foreach (var piece in DemoArticle.Slice())
        {
            if (MockFailure.ShouldFail(failAfter, emitted)) break;

            emitted++;
            frames.Add(Frame(model, piece, null, promptTokens, DemoArticle.EstimateTokens(piece) * emitted));
        }

        frames.Add(Frame(model, null, "STOP", promptTokens, completionTokens));

        await SseWriter.WriteJsonAsync(response, JsonSerializer.Serialize(frames, MockJson.Options),
            cancellationToken);
    }

    /// <summary>
    ///     写一帧 SSE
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
        => SseWriter.WriteAsync(response, null,
            JsonSerializer.Serialize(Frame(model, text, finishReason, promptTokens, completionTokens), MockJson.Options),
            cancellationToken);

    /// <summary>
    ///     组装一帧的响应体
    /// </summary>
    /// <param name="model">模型名</param>
    /// <param name="text">本帧文本，为 null 时只带结束原因</param>
    /// <param name="finishReason">结束原因</param>
    /// <param name="promptTokens">输入用量</param>
    /// <param name="completionTokens">当前累计输出用量</param>
    /// <returns>该帧</returns>
    /// <remarks>
    ///     末帧的 <c>content</c> 整个省略而不是给空的 <c>parts</c>——官方在只带结束原因的帧上就是这样，
    ///     网关必须能处理「这个字段不存在」。
    /// </remarks>
    private static GeminiChatResponse Frame(string model, string? text, string? finishReason, int promptTokens,
        int completionTokens)
    {
        return new GeminiChatResponse
        {
            Candidates =
            [
                new GeminiChatCandidate
                {
                    Content = text is null
                        ? null
                        : new GeminiChatContent
                        {
                            Role = "model",
                            Parts = [new GeminiChatPart { Text = text }]
                        },
                    FinishReason = finishReason
                }
            ],
            UsageMetadata = Usage(promptTokens, completionTokens),
            ModelVersion = model
        };
    }

    /// <summary>
    ///     写一个整块的 500 错误，用于非 SSE 分支的失败注入
    /// </summary>
    /// <param name="response">响应对象</param>
    /// <param name="cancellationToken">取消令牌</param>
    private static Task WriteJsonErrorAsync(HttpResponse response, CancellationToken cancellationToken)
    {
        var body = new
        {
            error = new
            {
                code = 500,
                message = MockError.NextMessage(),
                status = "INTERNAL"
            }
        };

        return SseWriter.WriteJsonAsync(response, StatusCodes.Status500InternalServerError,
            JsonSerializer.Serialize(body, MockJson.Options), cancellationToken);
    }

    /// <summary>
    ///     写一个流内错误帧，用于 SSE 分支的中途失败
    /// </summary>
    /// <param name="response">响应对象</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <remarks>
    ///     流已经开始，状态码早发出去了，只能往流里补一帧错误——这正是网关最需要处理的场景。
    /// </remarks>
    private static Task WriteStreamErrorAsync(HttpResponse response, CancellationToken cancellationToken)
    {
        var body = new
        {
            error = new
            {
                code = 500,
                message = MockError.NextMessage(),
                status = "INTERNAL"
            }
        };

        return SseWriter.WriteAsync(response, null, JsonSerializer.Serialize(body, MockJson.Options),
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
