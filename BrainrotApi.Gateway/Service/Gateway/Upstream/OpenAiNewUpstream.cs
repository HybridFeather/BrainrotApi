using System.Text.Json.Nodes;
using BrainrotApi.Core.Object.DataTransfer.Chat;
using BrainrotApi.Core.Object.DataTransfer.Model;
using Microsoft.AspNetCore.Http;

namespace BrainrotApi.Gateway.Service.Gateway.Upstream;

/// <summary>
///     OpenAI 新接口适配器：<c>POST /v1/responses</c>
/// </summary>
/// <remarks>
///     转换要点：
///     <list type="bullet">
///         <item>没有 <c>[DONE]</c> 哨兵，靠 <c>response.completed</c> 事件判断结束；</item>
///         <item>正文在 <c>response.output_text.delta</c> 事件的 <c>delta</c> 字段；</item>
///         <item>用量字段是 <c>input_tokens</c> / <c>output_tokens</c> / <c>total_tokens</c>；</item>
///         <item>非流式时正文埋在 <c>output[0].content[0].text</c>，不是顶层的单个字符串。</item>
///     </list>
/// </remarks>
public class OpenAiNewUpstream(HttpClient httpClient) : MockUpstreamBase(httpClient), IUpstream
{
    /// <summary>
    ///     上游名称
    /// </summary>
    public string Name => "openai-new";

    /// <summary>
    ///     转发到新接口，并把事件流翻译成 OpenAI chat 格式
    /// </summary>
    /// <param name="request">客户端请求</param>
    /// <param name="response">客户端响应</param>
    /// <param name="cancellationToken">取消令牌</param>
    public async Task RelayAsync(ChatGptRequest request, HttpResponse response, CancellationToken cancellationToken)
    {
        var payload = new ChatGptNewRequest
        {
            Model = request.Model,
            // 新接口的输入叫 input，可以是字符串，也可以是消息数组
            Input = JsonValue.Create(ChatOut.PromptText(request)),
            Stream = request.Stream,
            FailAfter = request.FailAfter
        };

        using var message = new HttpRequestMessage(HttpMethod.Post, $"{BaseUrl}/v1/responses");
        message.Content = Json(payload);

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

            switch (frame.Name)
            {
                case "response.output_text.delta":
                    await writer.DeltaAsync(node["delta"]?.GetValue<string>() ?? string.Empty, cancellationToken);
                    break;

                case "response.completed":
                    usage = UsageOf(node["response"]);
                    // 新接口的结束原因是隐式的：状态变成 completed 就是正常收尾
                    finishReason = "stop";
                    break;

                case "response.failed":
                case "error":
                    // 已经写了头，改不了状态码，只能记下原因，收尾时补一帧错误
                    error = node["message"]?.GetValue<string>() ?? "上游在流中途报错";
                    break;
            }

            if (error is not null) break;
        }

        if (error is not null)
        {
            await OpenAiStreamWriter.WriteStreamErrorAsync(response, error, cancellationToken);
            return;
        }

        await writer.FinishAsync(finishReason, usage, cancellationToken);
    }

    /// <summary>
    ///     从非流式响应里取正文与用量
    /// </summary>
    /// <param name="node">上游响应</param>
    /// <param name="model">对外声称的模型名</param>
    /// <returns>OpenAI chat 形状的响应</returns>
    private static ChatGptResponse Whole(JsonNode? node, string model)
    {
        var text = node?["output"]?[0]?["content"]?[0]?["text"]?.GetValue<string>() ?? string.Empty;

        return new ChatGptResponse
        {
            Id = node?["id"]?.GetValue<string>() ?? string.Empty,
            Created = node?["created_at"]?.GetValue<long>() ?? 0,
            Model = model,
            Choices =
            [
                new ChatGptChoice
                {
                    Index = 0,
                    Message = new ChatGptMessage { Role = "assistant", Content = JsonValue.Create(text) },
                    FinishReason = "stop"
                }
            ],
            Usage = UsageOf(node)
        };
    }

    /// <summary>
    ///     从 <c>response</c> 节点里取用量
    /// </summary>
    /// <param name="node">响应节点，非流式时是顶层，流式时是 <c>response.completed.response</c></param>
    /// <returns>用量；缺失时返回 null</returns>
    private static ChatGptUsage? UsageOf(JsonNode? node)
    {
        var usage = node?["usage"];
        if (usage is null) return null;

        return new ChatGptUsage
        {
            PromptTokens = usage["input_tokens"]?.GetValue<int>() ?? 0,
            CompletionTokens = usage["output_tokens"]?.GetValue<int>() ?? 0,
            TotalTokens = usage["total_tokens"]?.GetValue<int>() ?? 0
        };
    }
}
