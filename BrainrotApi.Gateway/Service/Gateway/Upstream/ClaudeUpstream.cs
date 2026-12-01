using System.Text.Json;
using System.Text.Json.Nodes;
using BrainrotApi.Core.Object.DataTransfer.Chat;
using BrainrotApi.Core.Object.DataTransfer.Model;
using Microsoft.AspNetCore.Http;

namespace BrainrotApi.Gateway.Service.Gateway.Upstream;

/// <summary>
///     Claude Messages 适配器：<c>POST /v1/messages</c>
/// </summary>
/// <remarks>
///     转换要点，四处都与 OpenAI 不同：
///     <list type="bullet">
///         <item>每个事件都有名字，名字只在 <c>event:</c> 行里，JSON 里的 <c>type</c> 是冗余的；</item>
///         <item>正文在 <c>content_block_delta</c> 的 <c>delta.text</c>；</item>
///         <item>用量分成两半：输入侧在 <c>message_start</c>，输出侧在 <c>message_delta</c>；</item>
///         <item>结束原因叫 <c>stop_reason</c>，取值 <c>end_turn</c>，要映射成 OpenAI 的 <c>stop</c>。</item>
///     </list>
///     <para>
///         上游响应用 <see cref="ClaudeChatResponse" /> 与 <see cref="ClaudeStreamEvent" /> 强类型承接，
///         字段名拼错在编译期就会暴露；跨格式转换本来就要重建，解析时丢掉的未知字段不算额外损失。
///     </para>
/// </remarks>
public class ClaudeUpstream(HttpClient httpClient) : MockUpstreamBase(httpClient), IUpstream
{
    /// <summary>
    ///     上游名称
    /// </summary>
    public string Name => "claude";

    /// <summary>
    ///     转发到 Messages 接口，并把具名事件翻译成 OpenAI chat 格式
    /// </summary>
    /// <param name="request">客户端请求</param>
    /// <param name="response">客户端响应</param>
    /// <param name="cancellationToken">取消令牌</param>
    public async Task RelayAsync(ChatGptRequest request, HttpResponse response, CancellationToken cancellationToken)
    {
        var payload = new ClaudeChatRequest
        {
            Model = request.Model,
            // Messages 接口要求必填，客户端没给就给个兜底值
            MaxTokens = request.MaxTokens ?? 1024,
            Messages = [.. request.Messages.Select(message => new ClaudeChatMessage
            {
                Role = message.Role,
                Content = message.Content?.DeepClone()
            })],
            Stream = request.Stream,
            FailAfter = request.FailAfter
        };

        using var message = new HttpRequestMessage(HttpMethod.Post, $"{BaseUrl}/v1/messages")
        {
            Content = Json(payload)
        };

        message.Headers.Add("x-api-key", "mock-key");
        message.Headers.Add("anthropic-version", "2023-06-01");

        using var upstream = await SendAsync(message, cancellationToken);

        if (!upstream.IsSuccessStatusCode)
        {
            await RelayFailureAsync(response, upstream, cancellationToken);
            return;
        }

        await using var stream = await upstream.Content.ReadAsStreamAsync(cancellationToken);

        if (!request.Stream)
        {
            var whole = await JsonSerializer.DeserializeAsync<ClaudeChatResponse>(stream, JsonOptions,
                cancellationToken);

            if (whole is null)
            {
                await OpenAiStreamWriter.WriteErrorAsync(response, StatusCodes.Status502BadGateway,
                    "上游返回了无法解析的响应。", cancellationToken);
                return;
            }

            await OpenAiStreamWriter.WriteWholeAsync(response, Whole(whole, request.Model), cancellationToken);
            return;
        }

        await RelayStreamAsync(response, stream, request.Model, cancellationToken);
    }

    /// <summary>
    ///     逐事件转发流式响应
    /// </summary>
    /// <param name="response">客户端响应</param>
    /// <param name="stream">上游响应体流</param>
    /// <param name="model">对外声称的模型名</param>
    /// <param name="cancellationToken">取消令牌</param>
    private static async Task RelayStreamAsync(HttpResponse response, Stream stream, string model,
        CancellationToken cancellationToken)
    {
        var writer = new OpenAiStreamWriter(response, model);
        await writer.StartAsync(cancellationToken);

        // 用量分两半到达，必须跨事件攒着
        var promptTokens = 0;
        var completionTokens = 0;
        string? finishReason = null;
        string? error = null;

        await foreach (var frame in SseReader.ReadAsync(stream, cancellationToken))
        {
            var streamEvent = TryParse(frame.Data);
            if (streamEvent is null) continue;

            switch (streamEvent)
            {
                case ClaudeMessageStartEvent start:
                    promptTokens = start.Message?.Usage?.InputTokens ?? 0;
                    break;

                case ClaudeContentBlockDeltaEvent { Delta: { } delta }:
                    if (delta.Type != "text_delta")
                    {
                        // thinking_delta / input_json_delta 尚未实现。
                        // 静默跳过会让「工具调用失效」变成一句「模型有时不回话」，所以显式失败。
                        error = $"网关尚不支持 Claude 的 {delta.Type} 增量。";
                        break;
                    }

                    await writer.DeltaAsync(delta.Text ?? string.Empty, cancellationToken);
                    break;

                case ClaudeMessageDeltaEvent messageDelta:
                    completionTokens = messageDelta.Usage?.OutputTokens ?? completionTokens;
                    finishReason = MapStopReason(messageDelta.Delta?.StopReason);
                    break;

                case ClaudeStreamErrorEvent streamError:
                    error = streamError.Error?.Message ?? "上游在流中途报错";
                    break;

                // message_stop 是具名收尾；content_block_start / stop 在纯文本场景没有有效载荷；ping 忽略
            }

            if (error is not null) break;
        }

        if (error is not null)
        {
            await OpenAiStreamWriter.WriteStreamErrorAsync(response, error, cancellationToken);
            return;
        }

        await writer.FinishAsync(finishReason, new ChatGptUsage
        {
            PromptTokens = promptTokens,
            CompletionTokens = completionTokens,
            TotalTokens = promptTokens + completionTokens
        }, cancellationToken);
    }

    /// <summary>
    ///     把一帧解析成具体事件
    /// </summary>
    /// <param name="data">帧内容</param>
    /// <returns>不认识的事件或非 JSON 帧返回 null</returns>
    /// <remarks>
    ///     跳过而不是抛：上游新增事件类型、或者中间件插入的私有帧，都不该让整条流断掉。
    /// </remarks>
    private static ClaudeStreamEvent? TryParse(string data)
    {
        try
        {
            return JsonSerializer.Deserialize<ClaudeStreamEvent>(data, JsonOptions);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>
    ///     把 Claude 的结束原因映射成 OpenAI 的取值
    /// </summary>
    /// <param name="stopReason">上游取值</param>
    /// <returns>OpenAI 的 <c>finish_reason</c></returns>
    private static string? MapStopReason(string? stopReason) => stopReason switch
    {
        null => null,
        "end_turn" => "stop",
        "stop_sequence" => "stop",
        "max_tokens" => "length",
        "tool_use" => "tool_calls",
        "refusal" => "content_filter",
        _ => "stop"
    };

    /// <summary>
    ///     把非流式响应转成 OpenAI 形状
    /// </summary>
    /// <param name="upstream">上游响应</param>
    /// <param name="model">对外声称的模型名</param>
    /// <returns>OpenAI chat 形状的响应</returns>
    private static ChatGptResponse Whole(ClaudeChatResponse upstream, string model)
    {
        // 正文是 content 数组里各文本块的拼接，不是单个字符串字段
        var text = string.Concat(upstream.Content.Select(block => block.Text));

        var promptTokens = upstream.Usage?.InputTokens ?? 0;
        var completionTokens = upstream.Usage?.OutputTokens ?? 0;

        return new ChatGptResponse
        {
            Id = upstream.Id,
            Created = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
            Model = model,
            Choices =
            [
                new ChatGptChoice
                {
                    Index = 0,
                    Message = new ChatGptMessage { Role = "assistant", Content = JsonValue.Create(text) },
                    FinishReason = MapStopReason(upstream.StopReason) ?? "stop"
                }
            ],
            Usage = new ChatGptUsage
            {
                PromptTokens = promptTokens,
                CompletionTokens = completionTokens,
                TotalTokens = promptTokens + completionTokens
            }
        };
    }
}
