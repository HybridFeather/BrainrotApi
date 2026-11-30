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
///         还有 <c>ping</c> 心跳事件，必须能安静地忽略。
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
            Fail = request.Fail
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
            var whole = await JsonNode.ParseAsync(stream, cancellationToken: cancellationToken);
            await OpenAiStreamWriter.WriteWholeAsync(response, Whole(whole, request.Model), cancellationToken);
            return;
        }

        var writer = new OpenAiStreamWriter(response, request.Model);
        await writer.StartAsync(cancellationToken);

        var promptTokens = 0;
        var completionTokens = 0;
        string? finishReason = null;
        string? error = null;

        await foreach (var frame in SseReader.ReadAsync(stream, cancellationToken))
        {
            if (!TryParse(frame.Data, out var node) || node is null) continue;

            switch (frame.Name)
            {
                case "message_start":
                    promptTokens = node["message"]?["usage"]?["input_tokens"]?.GetValue<int>() ?? 0;
                    break;

                case "content_block_delta":
                    await writer.DeltaAsync(node["delta"]?["text"]?.GetValue<string>() ?? string.Empty,
                        cancellationToken);
                    break;

                case "message_delta":
                    completionTokens = node["usage"]?["output_tokens"]?.GetValue<int>() ?? completionTokens;
                    finishReason = MapStopReason(node["delta"]?["stop_reason"]?.GetValue<string>());
                    break;

                case "message_stop":
                    // 具名收尾事件，没有 [DONE] 这种哨兵
                    break;

                case "error":
                    // Claude 的流内错误是独立事件，嵌在 error.message 里
                    error = node["error"]?["message"]?.GetValue<string>() ?? "上游在流中途报错";
                    break;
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
    ///     从非流式响应里取正文与用量
    /// </summary>
    /// <param name="node">上游响应</param>
    /// <param name="model">对外声称的模型名</param>
    /// <returns>OpenAI chat 形状的响应</returns>
    private static ChatGptResponse Whole(JsonNode? node, string model)
    {
        // 正文是 content 数组里的 text 块，不是单个字符串字段
        var text = node?["content"]?[0]?["text"]?.GetValue<string>() ?? string.Empty;

        var promptTokens = node?["usage"]?["input_tokens"]?.GetValue<int>() ?? 0;
        var completionTokens = node?["usage"]?["output_tokens"]?.GetValue<int>() ?? 0;

        return new ChatGptResponse
        {
            Id = node?["id"]?.GetValue<string>() ?? string.Empty,
            Created = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
            Model = model,
            Choices =
            [
                new ChatGptChoice
                {
                    Index = 0,
                    Message = new ChatGptMessage { Role = "assistant", Content = JsonValue.Create(text) },
                    FinishReason = MapStopReason(node?["stop_reason"]?.GetValue<string>()) ?? "stop"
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
