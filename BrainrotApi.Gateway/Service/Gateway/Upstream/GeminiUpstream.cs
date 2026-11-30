using System.Text;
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
            Fail = request.Fail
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
            var whole = await JsonNode.ParseAsync(stream, cancellationToken: cancellationToken);
            await OpenAiStreamWriter.WriteWholeAsync(response, Whole(whole, request.Model), cancellationToken);
            return;
        }

        var writer = new OpenAiStreamWriter(response, request.Model);
        await writer.StartAsync(cancellationToken);

        ChatGptUsage? usage = null;
        string? finishReason = null;
        string? error = null;

        await foreach (var frame in SseReader.ReadAsync(stream, cancellationToken))
        {
            if (!TryParse(frame.Data, out var node) || node is null) continue;

            // Gemini 没有事件名，出错时帧里直接是一个 error 对象
            if (node["error"] is { } failure)
            {
                error = failure["message"]?.GetValue<string>() ?? "上游在流中途报错";
                break;
            }

            // 没有事件名，只能看 candidates[0] 里的内容
            var candidate = node["candidates"]?[0];
            if (candidate is null) continue;

            await writer.DeltaAsync(TextOf(candidate), cancellationToken);

            finishReason = MapFinishReason(candidate["finishReason"]?.GetValue<string>()) ?? finishReason;

            // 累计值，直接覆盖而不是累加
            if (node["usageMetadata"] is { } metadata)
                usage = new ChatGptUsage
                {
                    PromptTokens = metadata["promptTokenCount"]?.GetValue<int>() ?? 0,
                    CompletionTokens = metadata["candidatesTokenCount"]?.GetValue<int>() ?? 0,
                    TotalTokens = metadata["totalTokenCount"]?.GetValue<int>() ?? 0
                };
        }

        if (error is not null)
        {
            await OpenAiStreamWriter.WriteStreamErrorAsync(response, error, cancellationToken);
            return;
        }

        await writer.FinishAsync(finishReason, usage, cancellationToken);
    }

    /// <summary>
    ///     取一个候选里的全部文本片段
    /// </summary>    /// <param name="candidate">候选节点</param>
    /// <returns>拼接后的文本</returns>
    private static string TextOf(JsonNode candidate)
    {
        if (candidate["content"]?["parts"] is not JsonArray parts) return string.Empty;

        var builder = new StringBuilder();
        foreach (var part in parts)
            builder.Append(part?["text"]?.GetValue<string>() ?? string.Empty);

        return builder.ToString();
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
    ///     从非流式响应里取正文与用量
    /// </summary>
    /// <param name="node">上游响应</param>
    /// <param name="model">对外声称的模型名</param>
    /// <returns>OpenAI chat 形状的响应</returns>
    private static ChatGptResponse Whole(JsonNode? node, string model)
    {
        var candidate = node?["candidates"]?[0];
        var metadata = node?["usageMetadata"];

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
                    FinishReason = MapFinishReason(candidate?["finishReason"]?.GetValue<string>()) ?? "stop"
                }
            ],
            Usage = metadata is null
                ? null
                : new ChatGptUsage
                {
                    PromptTokens = metadata["promptTokenCount"]?.GetValue<int>() ?? 0,
                    CompletionTokens = metadata["candidatesTokenCount"]?.GetValue<int>() ?? 0,
                    TotalTokens = metadata["totalTokenCount"]?.GetValue<int>() ?? 0
                }
        };
    }
}
