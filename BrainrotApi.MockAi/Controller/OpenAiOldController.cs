using System.Text.Json;
using BrainrotApi.Core.Object.DataTransfer.Chat;
using BrainrotApi.MockAi.Service;
using Microsoft.AspNetCore.Mvc;

namespace BrainrotApi.MockAi.Controller;

/// <summary>
///     OpenAI 老接口：<c>POST /v1/chat/completions</c>
/// </summary>
/// <remarks>
///     每帧一个 <c>chat.completion.chunk</c>，内容在 <c>choices[0].delta</c>，是增量不是累积；
///     流结束发字面量 <c>data: [DONE]</c>（不是 JSON）。
///     <para>
///         <c>usage</c> 默认不发，只有请求带 <c>stream_options.include_usage</c> 时才补一帧——
///         这就是网关必须先替客户端补上这个参数、才能拿到用量结算的原因。
///     </para>
///     <para>
///         <c>fail_after = N</c> 时在输出 N 帧正文之后改写成一帧错误，形状按 OpenAI 的
///         <c>{"error": {...}}</c>，并且**不再发 <c>[DONE]</c>**，模拟真实的中途失败。
///     </para>
/// </remarks>
[ApiController]
[Route("v1/chat/completions")]
public class OpenAiOldController(IHttpContextAccessor httpContextAccessor)
{
    /// <summary>
    ///     创建一次对话补全
    /// </summary>
    /// <param name="body">上游格式请求</param>
    /// <returns>响应写完即完成</returns>
    [HttpPost]
    public async Task CompletionsAsync([FromBody] ChatGptRequest body)
    {
        var http = httpContextAccessor.HttpContext
                   ?? throw new InvalidOperationException("当前请求没有 HttpContext。");

        var cancellationToken = http.RequestAborted;
        var id = $"chatcmpl-mock-{Guid.NewGuid():N}";
        var created = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        var promptTokens = DemoArticle.EstimateTokens(JsonSerializer.Serialize(body, MockJson.Options));
        var completionTokens = DemoArticle.EstimateTokens(DemoArticle.Text);

        if (!body.Stream)
        {
            // 非流式没有「中途」可言：要注入失败就在写出任何字节之前整块报错
            if (MockFailure.ShouldFail(body.FailAfter, 0))
            {
                await WriteJsonErrorAsync(http.Response, cancellationToken);
                return;
            }

            await SseWriter.WriteJsonAsync(http.Response, JsonSerializer.Serialize(new ChatGptResponse
            {
                Id = id,
                Created = created,
                Model = body.Model,
                Choices =
                [
                    new ChatGptChoice
                    {
                        Message = new ChatGptMessage
                        {
                            Role = "assistant",
                            Content = JsonSerializer.SerializeToNode(DemoArticle.Text)
                        },
                        FinishReason = "stop"
                    }
                ],
                Usage = Usage(promptTokens, completionTokens)
            }, MockJson.Options), cancellationToken);
            return;
        }

        await SseWriter.StartAsync(http.Response, cancellationToken);

        await FrameAsync(http.Response, id, created, body.Model,
            new ChatGptMessage { Role = "assistant", Content = JsonSerializer.SerializeToNode(string.Empty) },
            null, null, cancellationToken);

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
            await FrameAsync(http.Response, id, created, body.Model,
                new ChatGptMessage { Content = JsonSerializer.SerializeToNode(piece) },
                null, null, cancellationToken);
        }

        await FrameAsync(http.Response, id, created, body.Model, null, "stop", null, cancellationToken);

        if (body.StreamOptions?.IncludeUsage ?? false)
            await FrameAsync(http.Response, id, created, body.Model, null, null,
                Usage(promptTokens, completionTokens), cancellationToken);

        await SseWriter.WriteDoneAsync(http.Response, cancellationToken);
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
    ///     写一个流内错误帧
    /// </summary>
    /// <param name="response">响应对象</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <remarks>
    ///     流已经开始，状态码改不了，只能往流里补一帧错误；且不能再发 <c>[DONE]</c>，
    ///     否则客户端会把它当成正常收尾。
    /// </remarks>
    private static Task WriteStreamErrorAsync(HttpResponse response, CancellationToken cancellationToken)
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

        return SseWriter.WriteAsync(response, null, JsonSerializer.Serialize(body, MockJson.Options),
            cancellationToken);
    }

    /// <summary>
    ///     写一帧
    /// </summary>
    /// <param name="response">响应对象</param>
    /// <param name="id">响应标识</param>
    /// <param name="created">创建时间</param>
    /// <param name="model">模型名</param>
    /// <param name="delta">增量，为 null 时写空 choices</param>
    /// <param name="finishReason">结束原因</param>
    /// <param name="usage">用量，非 null 时 choices 为空数组</param>
    /// <param name="cancellationToken">取消令牌</param>
    private static Task FrameAsync(HttpResponse response, string id, long created, string model,
        ChatGptMessage? delta, string? finishReason, ChatGptUsage? usage, CancellationToken cancellationToken)
    {
        var chunk = new ChatGptResponse
        {
            Id = id,
            Object = "chat.completion.chunk",
            Created = created,
            Model = model,
            Choices = delta is null ? [] : [new ChatGptChoice { Delta = delta, FinishReason = finishReason }],
            Usage = usage
        };

        return SseWriter.WriteAsync(response, null, JsonSerializer.Serialize(chunk, MockJson.Options),
            cancellationToken);
    }

    /// <summary>
    ///     组装用量
    /// </summary>
    /// <param name="promptTokens">输入用量</param>
    /// <param name="completionTokens">输出用量</param>
    /// <returns>用量对象</returns>
    private static ChatGptUsage Usage(int promptTokens, int completionTokens) => new()
    {
        PromptTokens = promptTokens,
        CompletionTokens = completionTokens,
        TotalTokens = promptTokens + completionTokens
    };
}
