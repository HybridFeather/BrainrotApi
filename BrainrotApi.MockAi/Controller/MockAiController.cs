using System.Text.Json;
using BrainrotApi.Core.Object.DataTransfer.Chat;
using BrainrotApi.MockAi.Service;
using Microsoft.AspNetCore.Mvc;

namespace BrainrotApi.MockAi.Controller;

/// <summary>
///     模拟上游：四条协议共用一个控制器，路径写在各自的 action 上
/// </summary>
[ApiController]
public class MockAiController(IHttpContextAccessor httpContextAccessor)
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
    ///     OpenAI 老接口：<c>POST /v1/chat/completions</c>
    /// </summary>
    /// <param name="body">上游格式请求</param>
    /// <returns>响应写完即完成</returns>
    [HttpPost]
    [Route("v1/chat/completions")]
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
                await WriteOpenAiJsonErrorAsync(http.Response, cancellationToken);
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
                Usage = OpenAiUsage(promptTokens, completionTokens)
            }, MockJson.Options), cancellationToken);
            return;
        }

        await SseWriter.StartAsync(http.Response, cancellationToken);

        await OpenAiFrameAsync(http.Response, id, created, body.Model,
            new ChatGptMessage { Role = "assistant", Content = JsonSerializer.SerializeToNode(string.Empty) },
            null, null, cancellationToken);

        var emitted = 0;
        foreach (var piece in DemoArticle.Slice())
        {
            await Task.Delay(DemoArticle.FrameDelay, cancellationToken);

            if (MockFailure.ShouldFail(body.FailAfter, emitted))
            {
                await WriteOpenAiStreamErrorAsync(http.Response, cancellationToken);
                return;
            }

            emitted++;
            await OpenAiFrameAsync(http.Response, id, created, body.Model,
                new ChatGptMessage { Content = JsonSerializer.SerializeToNode(piece) },
                null, null, cancellationToken);
        }

        await OpenAiFrameAsync(http.Response, id, created, body.Model, null, "stop", null, cancellationToken);

        if (body.StreamOptions?.IncludeUsage ?? false)
            await OpenAiFrameAsync(http.Response, id, created, body.Model, null, null,
                OpenAiUsage(promptTokens, completionTokens), cancellationToken);

        await SseWriter.WriteDoneAsync(http.Response, cancellationToken);
    }

    /// <summary>
    ///     OpenAI 新接口：<c>POST /v1/responses</c>
    /// </summary>
    /// <param name="body">上游格式请求</param>
    /// <returns>响应写完即完成</returns>
    [HttpPost]
    [Route("v1/responses")]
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
                await WriteOpenAiJsonErrorAsync(http.Response, cancellationToken);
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
    ///     Claude Messages 接口：<c>POST /v1/messages</c>
    /// </summary>
    /// <param name="body">上游格式请求</param>
    /// <returns>响应写完即完成</returns>
    [HttpPost]
    [Route("v1/messages")]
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
            await WriteClaudeErrorAsync(http.Response, OverloadedStatus, "overloaded_error",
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
    ///     Gemini 接口：<c>POST /v1beta/models/{model}:tell</c>
    /// </summary>
    /// <param name="path">形如 <c>model:streamGenerateContent</c> 的剩余路径</param>
    /// <param name="body">上游格式请求</param>
    /// <returns>响应写完即完成</returns>
    [HttpPost]
    [Route("v1beta/models/{*path}")]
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
            await WriteGeminiJsonErrorAsync(http.Response, cancellationToken);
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
                UsageMetadata = GeminiUsage(promptTokens, completionTokens),
                ModelVersion = model
            }, MockJson.Options), cancellationToken);
            return;
        }

        if (!wantsSse)
        {
            await GeminiBufferedStreamAsync(http.Response, model, promptTokens, completionTokens, body.FailAfter,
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
                await WriteGeminiStreamErrorAsync(http.Response, cancellationToken);
                return;
            }

            emitted++;
            var runningTokens = DemoArticle.EstimateTokens(piece) * emitted;
            await GeminiFrameAsync(http.Response, model, piece, null, promptTokens, runningTokens,
                cancellationToken);
        }

        await GeminiFrameAsync(http.Response, model, null, "STOP", promptTokens, completionTokens,
            cancellationToken);
    }

    /// <summary>
    ///     校验官方要求的两个请求头
    /// </summary>
    /// <param name="http">当前请求</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>通过返回 true；不通过时已经写好错误响应</returns>
    private static async Task<bool> PassesAuthAsync(HttpContext http, CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(http.Request.Headers["x-api-key"]))
        {
            await WriteClaudeErrorAsync(http.Response, StatusCodes.Status401Unauthorized, "authentication_error",
                "x-api-key header is required", cancellationToken);
            return false;
        }

        if (string.IsNullOrEmpty(http.Request.Headers[RequiredVersionHeader]))
        {
            await WriteClaudeErrorAsync(http.Response, StatusCodes.Status400BadRequest, "invalid_request_error",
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
    private static Task WriteClaudeErrorAsync(HttpResponse response, int statusCode, string errorType, string message,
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
    ///     写一个整块的 OpenAI 风格 500 错误，用于非流式分支的失败注入
    /// </summary>
    /// <param name="response">响应对象</param>
    /// <param name="cancellationToken">取消令牌</param>
    private static Task WriteOpenAiJsonErrorAsync(HttpResponse response, CancellationToken cancellationToken)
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
    ///     写一个 OpenAI 风格的流内错误帧
    /// </summary>
    /// <param name="response">响应对象</param>
    /// <param name="cancellationToken">取消令牌</param>
    private static Task WriteOpenAiStreamErrorAsync(HttpResponse response, CancellationToken cancellationToken)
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

    /// <summary>
    ///     写一帧 OpenAI 老接口的 chunk
    /// </summary>
    /// <param name="response">响应对象</param>
    /// <param name="id">响应标识</param>
    /// <param name="created">创建时间</param>
    /// <param name="model">模型名</param>
    /// <param name="delta">增量，为 null 时写空 choices</param>
    /// <param name="finishReason">结束原因</param>
    /// <param name="usage">用量，非 null 时 choices 为空数组</param>
    /// <param name="cancellationToken">取消令牌</param>
    private static Task OpenAiFrameAsync(HttpResponse response, string id, long created, string model,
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
    ///     组装 OpenAI 老接口的用量
    /// </summary>
    /// <param name="promptTokens">输入用量</param>
    /// <param name="completionTokens">输出用量</param>
    /// <returns>用量对象</returns>
    private static ChatGptUsage OpenAiUsage(int promptTokens, int completionTokens) => new()
    {
        PromptTokens = promptTokens,
        CompletionTokens = completionTokens,
        TotalTokens = promptTokens + completionTokens
    };

    /// <summary>
    ///     <c>streamGenerateContent</c> 不带 <c>alt=sse</c> 时的返回形态：一个 JSON 数组
    /// </summary>
    /// <param name="response">响应对象</param>
    /// <param name="model">模型名</param>
    /// <param name="promptTokens">输入用量</param>
    /// <param name="completionTokens">输出用量</param>
    /// <param name="failAfter">失败注入点</param>
    /// <param name="cancellationToken">取消令牌</param>
    private static async Task GeminiBufferedStreamAsync(HttpResponse response, string model, int promptTokens,
        int completionTokens, int? failAfter, CancellationToken cancellationToken)
    {
        var frames = new List<GeminiChatResponse>();
        var emitted = 0;

        foreach (var piece in DemoArticle.Slice())
        {
            if (MockFailure.ShouldFail(failAfter, emitted)) break;

            emitted++;
            frames.Add(GeminiFrame(model, piece, null, promptTokens, DemoArticle.EstimateTokens(piece) * emitted));
        }

        frames.Add(GeminiFrame(model, null, "STOP", promptTokens, completionTokens));

        await SseWriter.WriteJsonAsync(response, JsonSerializer.Serialize(frames, MockJson.Options),
            cancellationToken);
    }

    /// <summary>
    ///     写一帧 Gemini 的 SSE
    /// </summary>
    /// <param name="response">响应对象</param>
    /// <param name="model">模型名</param>
    /// <param name="text">本帧文本，为 null 时只带结束原因</param>
    /// <param name="finishReason">结束原因</param>
    /// <param name="promptTokens">输入用量</param>
    /// <param name="completionTokens">当前累计输出用量</param>
    /// <param name="cancellationToken">取消令牌</param>
    private static Task GeminiFrameAsync(HttpResponse response, string model, string? text, string? finishReason,
        int promptTokens, int completionTokens, CancellationToken cancellationToken)
        => SseWriter.WriteAsync(response, null,
            JsonSerializer.Serialize(
                GeminiFrame(model, text, finishReason, promptTokens, completionTokens), MockJson.Options),
            cancellationToken);

    /// <summary>
    ///     组装一帧 Gemini 的响应体
    /// </summary>
    /// <param name="model">模型名</param>
    /// <param name="text">本帧文本，为 null 时只带结束原因</param>
    /// <param name="finishReason">结束原因</param>
    /// <param name="promptTokens">输入用量</param>
    /// <param name="completionTokens">当前累计输出用量</param>
    /// <returns>该帧</returns>
    private static GeminiChatResponse GeminiFrame(string model, string? text, string? finishReason, int promptTokens,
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
            UsageMetadata = GeminiUsage(promptTokens, completionTokens),
            ModelVersion = model
        };
    }

    /// <summary>
    ///     写一个整块的 Gemini 风格 500 错误，用于非 SSE 分支的失败注入
    /// </summary>
    /// <param name="response">响应对象</param>
    /// <param name="cancellationToken">取消令牌</param>
    private static Task WriteGeminiJsonErrorAsync(HttpResponse response, CancellationToken cancellationToken)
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
    ///     写一个 Gemini 风格的流内错误帧，用于 SSE 分支的中途失败
    /// </summary>
    /// <param name="response">响应对象</param>
    /// <param name="cancellationToken">取消令牌</param>
    private static Task WriteGeminiStreamErrorAsync(HttpResponse response, CancellationToken cancellationToken)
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
    ///     组装 Gemini 的累计用量
    /// </summary>
    /// <param name="promptTokens">输入用量</param>
    /// <param name="completionTokens">输出用量</param>
    /// <returns>用量对象</returns>
    private static GeminiChatUsage GeminiUsage(int promptTokens, int completionTokens) => new()
    {
        PromptTokenCount = promptTokens,
        CandidatesTokenCount = completionTokens,
        TotalTokenCount = promptTokens + completionTokens
    };
}
