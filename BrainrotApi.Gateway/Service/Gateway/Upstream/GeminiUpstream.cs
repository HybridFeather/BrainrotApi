using System.Text.Json;
using System.Text.Json.Nodes;
using BrainrotApi.Core.Object.DataTransfer.Chat;
using BrainrotApi.Core.Object.DataTransfer.Model;
using Microsoft.AspNetCore.Http;

namespace BrainrotApi.Gateway.Service.Gateway.Upstream;

/// <summary>
///     Gemini 适配器：<c>POST /v1beta/models/{model}:streamGenerateContent</c>
/// </summary>
/// <remarks>
///     四家里差异最大的一个：
///     <list type="bullet">
///         <item>方法（流式与否）写在 URL 里，不在请求体里；</item>
///         <item>没有 <c>event:</c> 行，也没有任何结束哨兵，流结束就是连接结束；</item>
///         <item>正文在 <c>candidates[0].content.parts[].text</c>，可能是多段；</item>
///         <item><c>usageMetadata</c> 每帧都有且是累计值，取最后一帧即可，不能累加。</item>
///     </list>
///     <para>
///         <b>与非流式共用一个 DTO</b>：它的流帧和非流式响应同形，都是
///         <c>candidates[]</c> + <c>usageMetadata</c>，不像 Claude 那样每种事件一个结构，
///         所以 <see cref="GeminiChatResponse" /> 一个类型就够。
///     </para>
/// </remarks>
public class GeminiUpstream(HttpClient httpClient) : MockUpstreamBase(httpClient), IUpstream
{
    /// <summary>
    ///     上游名称
    /// </summary>
    public string Name => "gemini";

    /// <summary>
    ///     转发到 Gemini 接口，并把无名字的 data 帧翻译成 OpenAI chat 格式
    /// </summary>
    /// <param name="request">客户端请求</param>
    /// <param name="response">客户端响应</param>
    /// <param name="cancellationToken">取消令牌</param>
    public async Task RelayAsync(ChatGptRequest request, HttpResponse response, CancellationToken cancellationToken)
    {
        var payload = new GeminiChatRequest
        {
            // Gemini 的输入是 contents.parts，角色也不叫 assistant 而叫 model
            Contents =
            [
                new GeminiChatContent
                {
                    Role = "user",
                    Parts = [new GeminiChatPart { Text = ChatOut.PromptText(request) }]
                }
            ],
            FailAfter = request.FailAfter
        };

        var method = request.Stream ? "streamGenerateContent?alt=sse" : "generateContent";
        var url = $"{BaseUrl}/v1beta/models/{Uri.EscapeDataString(request.Model)}:{method}";

        using var message = new HttpRequestMessage(HttpMethod.Post, url) { Content = Json(payload) };
        using var upstream = await SendAsync(message, cancellationToken);

        if (!upstream.IsSuccessStatusCode)
        {
            await RelayFailureAsync(response, upstream, cancellationToken);
            return;
        }

        await using var stream = await upstream.Content.ReadAsStreamAsync(cancellationToken);

        if (!request.Stream)
        {
            var whole = await JsonSerializer.DeserializeAsync<GeminiChatResponse>(stream, JsonOptions,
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
    ///     逐帧转发流式响应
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

        GeminiChatResponse? usageFrame = null;
        string? finishReason = null;
        string? error = null;

        await foreach (var sseEvent in SseReader.ReadAsync(stream, cancellationToken))
        {
            var frame = TryParse(sseEvent.Data);
            if (frame is null) continue;

            // 流内错误：形状是顶层一个 error 对象，没有 candidates
            if (frame.Error is { } failure)
            {
                error = string.IsNullOrEmpty(failure.Message) ? "上游在流中途报错" : failure.Message;
                break;
            }

            var candidate = frame.Candidates.Count > 0 ? frame.Candidates[0] : null;
            if (candidate is null) continue;

            await writer.DeltaAsync(TextOf(candidate), cancellationToken);

            finishReason = MapFinishReason(candidate.FinishReason) ?? finishReason;

            // 累计值，直接覆盖而不是累加
            if (frame.UsageMetadata is not null) usageFrame = frame;
        }

        if (error is not null)
        {
            await OpenAiStreamWriter.WriteStreamErrorAsync(response, error, cancellationToken);
            return;
        }

        await writer.FinishAsync(finishReason, ToUsage(usageFrame?.UsageMetadata), cancellationToken);
    }

    /// <summary>
    ///     把一帧解析成响应对象
    /// </summary>
    /// <param name="data">帧内容</param>
    /// <returns>非 JSON 帧返回 null</returns>
    private static GeminiChatResponse? TryParse(string data)
    {
        try
        {
            return JsonSerializer.Deserialize<GeminiChatResponse>(data, JsonOptions);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>
    ///     取一个候选里的全部文本片段
    /// </summary>
    /// <param name="candidate">候选</param>
    /// <returns>拼接后的文本</returns>
    private static string TextOf(GeminiChatCandidate candidate)
    {
        var parts = candidate.Content?.Parts;
        if (parts is null || parts.Count == 0) return string.Empty;

        return string.Concat(parts.Select(part => part.Text));
    }

    /// <summary>
    ///     把 Gemini 的用量转成 OpenAI 的字段
    /// </summary>
    /// <param name="usage">上游用量，可能为 null</param>
    /// <returns>OpenAI 的用量；输入为 null 时返回 null</returns>
    private static ChatGptUsage? ToUsage(GeminiChatUsage? usage)
    {
        return usage is null
            ? null
            : new ChatGptUsage
            {
                PromptTokens = usage.PromptTokenCount,
                CompletionTokens = usage.CandidatesTokenCount,
                TotalTokens = usage.TotalTokenCount
            };
    }

    /// <summary>
    ///     把 Gemini 的结束原因映射成 OpenAI 的取值
    /// </summary>
    /// <param name="finishReason">上游取值</param>
    /// <returns>OpenAI 的 <c>finish_reason</c></returns>
    private static string? MapFinishReason(string? finishReason) => finishReason switch
    {
        null => null,
        "STOP" => "stop",
        "MAX_TOKENS" => "length",
        "SAFETY" => "content_filter",
        "RECITATION" => "content_filter",
        _ => "stop"
    };

    /// <summary>
    ///     把非流式响应转成 OpenAI 形状
    /// </summary>
    /// <param name="upstream">上游响应</param>
    /// <param name="model">对外声称的模型名</param>
    /// <returns>OpenAI chat 形状的响应</returns>
    private static ChatGptResponse Whole(GeminiChatResponse upstream, string model)
    {
        var candidate = upstream.Candidates.Count > 0 ? upstream.Candidates[0] : null;

        return new ChatGptResponse
        {
            Id = $"chatcmpl-{Guid.NewGuid():N}",
            Created = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
            Model = model,
            Choices =
            [
                new ChatGptChoice
                {
                    Index = 0,
                    Message = new ChatGptMessage
                    {
                        Role = "assistant",
                        Content = JsonValue.Create(candidate is null ? string.Empty : TextOf(candidate))
                    },
                    FinishReason = MapFinishReason(candidate?.FinishReason) ?? "stop"
                }
            ],
            Usage = ToUsage(upstream.UsageMetadata)
        };
    }
}
