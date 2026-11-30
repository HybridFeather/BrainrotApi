using System.Text.Json;
using System.Text.Json.Nodes;
using BrainrotApi.Core.Serialization;
using BrainrotApi.Gateway.Object.DataTransfer.Gateway;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.Logging;

namespace BrainrotApi.Gateway.Service.Gateway;

/// <summary>
///     Chat 的转发服务
/// </summary>
/// <remarks>
///     对应 new-api: controller/relay.go 的 <c>ChatCompletion</c> 加 relay/*_handler.go 的主链路。
///     <para>
///         <b>当前是演示实现</b>：不选渠道、不发上游请求，直接按固定节奏吐出一段写死的文章，
///         用来验证「SSE 怎么写、浏览器怎么收」这条通路。接入真实上游后，
///         <see cref="WriteStreamAsync" /> 里的循环会换成从上游响应流逐帧读取并原样透传。
///     </para>
///     <para>
///         选渠道、构造上游请求、用量换算、计费与消费日志都还没接入。
///     </para>
/// </remarks>
public class ChatService(ILogger<ChatService> logger)
{
    /// <summary>
    ///     演示用文章，切成若干片后逐帧发出
    /// </summary>
    private const string DemoArticle =
        "流式传输的核心不是让模型变快，而是把等待的时间摊平。传统请求要等整段文字全部生成完，再一次性交给客户端，" +
        "这段时间里浏览器只能转圈。流式反过来：模型每产出一小段，服务端就立刻把它写进连接，客户端收到多少就渲染多少。" +
        "用户看到文字一点点长出来，感受到的首字延迟从十几秒缩短到几百毫秒。代价是协议变复杂了——" +
        "一个 HTTP 响应里要装下许多独立的片段，每片自带结构，还得有一个明确的结束标记告诉客户端别再等了。" +
        "所以排错时不能用普通方式看响应体：它看起来像一堆残缺的 JSON，其实每一帧都是完整且可解析的。";

    /// <summary>
    ///     每帧之间的间隔，模拟模型逐字生成
    /// </summary>
    private static readonly TimeSpan FrameDelay = TimeSpan.FromMilliseconds(500);

    /// <summary>
    ///     每帧携带的字符数
    /// </summary>
    private const int FrameSize = 12;

    /// <summary>
    ///     与全局一致的序列化选项，避免每帧重新构造
    /// </summary>
    private static readonly JsonSerializerOptions JsonOptions = JsonSetup.CreateDefault();

    /// <summary>
    ///     处理一次 Chat Completions 请求
    /// </summary>
    /// <param name="request">客户端请求</param>
    /// <param name="http">当前请求上下文，用于写响应与监听断开</param>
    /// <returns>响应写完即完成；方法本身不返回值，因为响应体由这里直接写出</returns>
    /// <remarks>
    ///     对应 new-api: controller/relay.go 的 <c>ChatCompletion</c>。
    ///     <para>
    ///         返回值刻意是 <see cref="Task" /> 而不是 <c>Task&lt;T&gt;</c>：只要交给 MVC 的
    ///         输出格式器，它就会固定写 200、固定 <c>application/json</c>，并且要等 action 返回后
    ///         才开始写 body——流式与「原样透传上游」两条要求都会被破坏。
    ///     </para>
    /// </remarks>
    public async Task CompletionsAsync(ChatRequest request, HttpContext http)
    {
        logger.LogDebug("收到 Chat Completions 请求：{Model}，{Count} 条消息，流式 {Stream}",
            request.Model, request.Messages.Count, request.Stream);

        if (!request.Stream)
        {
            await WriteWholeAsync(request, http.Response, http.RequestAborted);
            return;
        }

        await WriteStreamAsync(request, http.Response, http.RequestAborted);
    }

    /// <summary>
    ///     以 SSE 逐帧写出演示文章
    /// </summary>
    /// <param name="request">客户端请求</param>
    /// <param name="response">响应对象</param>
    /// <param name="cancellationToken">客户端断开时触发的令牌</param>
    /// <remarks>
    ///     对应 new-api: relay/helper 里的流式写出逻辑（<c>helper.SetEventStreamHeaders</c> 及其调用方）。
    ///     <para>
    ///         顺序是硬约束：状态码与响应头必须在写出第一个字节之前设好。第一个字节发出去后
    ///         HTTP 头就定死了，之后再改只会让 Kestrel 抛异常。
    ///     </para>
    /// </remarks>
    private async Task WriteStreamAsync(ChatRequest request, HttpResponse response, CancellationToken cancellationToken)
    {
        response.StatusCode = StatusCodes.Status200OK;
        response.ContentType = "text/event-stream; charset=utf-8";
        response.Headers.CacheControl = "no-cache";
        // 前面挂反向代理（nginx）时需要的提示，本地直连没有影响
        response.Headers["X-Accel-Buffering"] = "no";

        // Kestrel 有自己的输出缓冲，不关掉的话 SSE 帧会攒满缓冲才发出去
        if (response.HttpContext.Features.Get<IHttpResponseBodyFeature>() is { } bodyFeature)
            bodyFeature.DisableBuffering();

        // 先把响应头推给客户端；事件源依赖这一步才能确认连接已建立
        await response.StartAsync(cancellationToken);

        var id = $"chatcmpl-demo-{Guid.NewGuid():N}";
        var created = DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        try
        {
            // 首帧只带 role，与 OpenAI 的形状一致
            await WriteChunkAsync(response,
                new JsonObject { ["role"] = "assistant", ["content"] = string.Empty },
                null, id, request.Model, created, cancellationToken);

            foreach (var piece in Slice(DemoArticle, FrameSize))
            {
                await Task.Delay(FrameDelay, cancellationToken);
                await WriteChunkAsync(response,
                    new JsonObject { ["content"] = piece },
                    null, id, request.Model, created, cancellationToken);
            }

            // 末帧 delta 是空对象，结束原因放在 finish_reason
            await WriteChunkAsync(response, new JsonObject(), "stop",
                id, request.Model, created, cancellationToken);

            // 演示里无条件补一帧 usage。真实实现要看请求是否带 stream_options.include_usage，
            // 不带的话上游根本不发这一帧，计费只能靠自己数 token。
            await WriteUsageAsync(response, request, id, created, cancellationToken);

            await WriteDoneAsync(response, cancellationToken);
        }
        catch (OperationCanceledException)
        {
            // 客户端中途断开。此时响应头早已发出，状态码改不了，只能停手并记账
            logger.LogInformation("客户端断开，流式响应中止：{Model}", request.Model);
        }
        catch (IOException ex)
        {
            // 连接被对端重置，同样属于「头已发出，无法补救」
            logger.LogWarning(ex, "写流式响应时连接中断：{Model}", request.Model);
        }
    }

    /// <summary>
    ///     非流式分支：一次性返回完整 JSON
    /// </summary>
    /// <param name="request">客户端请求</param>
    /// <param name="response">响应对象</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <remarks>
    ///     这里手写 body 而不是让 MVC 序列化，是为了让两条分支的出口保持一致；
    ///     真实实现里这一段应当是「读上游 JSON、只改 usage、其余字节原样写出」。
    /// </remarks>
    private async Task WriteWholeAsync(ChatRequest request, HttpResponse response, CancellationToken cancellationToken)
    {
        var payload = new ChatResponse
        {
            Id = $"chatcmpl-demo-{Guid.NewGuid():N}",
            Object = "chat.completion",
            Created = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
            Model = request.Model,
            Choices =
            [
                new ChatChoice
                {
                    Index = 0,
                    Message = new ChatMessage { Role = "assistant", Content = JsonValue.Create(DemoArticle) },
                    FinishReason = "stop"
                }
            ],
            Usage = EstimateUsage(request, DemoArticle)
        };

        response.StatusCode = StatusCodes.Status200OK;
        response.ContentType = "application/json; charset=utf-8";
        await response.WriteAsync(JsonSerializer.Serialize(payload, JsonOptions), cancellationToken);
    }

    /// <summary>
    ///     写一帧 <c>chat.completion.chunk</c>
    /// </summary>
    /// <param name="response">响应对象</param>
    /// <param name="delta">本帧的增量内容</param>
    /// <param name="finishReason">结束原因，null 时该字段为 JSON null</param>
    /// <param name="id">本次响应的标识</param>
    /// <param name="model">模型名</param>
    /// <param name="created">创建时间，Unix 秒</param>
    /// <param name="cancellationToken">取消令牌</param>
    private static Task WriteChunkAsync(HttpResponse response, JsonObject delta, string? finishReason,
        string id, string model, long created, CancellationToken cancellationToken)
    {
        var chunk = new JsonObject
        {
            ["id"] = id,
            // 流式的 object 是 chat.completion.chunk，与非流式的 chat.completion 不是同一个类型
            ["object"] = "chat.completion.chunk",
            ["created"] = created,
            ["model"] = model,
            ["choices"] = new JsonArray(new JsonObject
            {
                ["index"] = 0,
                ["delta"] = delta,
                ["finish_reason"] = finishReason
            })
        };

        return WriteFrameAsync(response, chunk.ToJsonString(JsonOptions), cancellationToken);
    }

    /// <summary>
    ///     写一帧用量统计
    /// </summary>
    /// <param name="response">响应对象</param>
    /// <param name="request">客户端请求，用来估输入侧用量</param>
    /// <param name="id">本次响应的标识</param>
    /// <param name="created">创建时间，Unix 秒</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <remarks>
    ///     这一帧的 <c>choices</c> 是空数组，客户端不能假设每帧都有内容。
    /// </remarks>
    private static Task WriteUsageAsync(HttpResponse response, ChatRequest request, string id, long created,
        CancellationToken cancellationToken)
    {
        var usage = EstimateUsage(request, DemoArticle);

        var chunk = new JsonObject
        {
            ["id"] = id,
            ["object"] = "chat.completion.chunk",
            ["created"] = created,
            ["model"] = request.Model,
            ["choices"] = new JsonArray(),
            ["usage"] = new JsonObject
            {
                ["prompt_tokens"] = usage.PromptTokens,
                ["completion_tokens"] = usage.CompletionTokens,
                ["total_tokens"] = usage.TotalTokens
            }
        };

        return WriteFrameAsync(response, chunk.ToJsonString(JsonOptions), cancellationToken);
    }

    /// <summary>
    ///     写终止哨兵
    /// </summary>
    /// <param name="response">响应对象</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <remarks>
    ///     <c>[DONE]</c> 不是 JSON，必须原样转发；客户端靠它区分「正常结束」和「连接被掐断」。
    /// </remarks>
    private static async Task WriteDoneAsync(HttpResponse response, CancellationToken cancellationToken)
    {
        await response.WriteAsync("data: [DONE]\n\n", cancellationToken);
        await response.Body.FlushAsync(cancellationToken);
    }

    /// <summary>
    ///     把一段文本包成一帧并立刻冲出去
    /// </summary>
    /// <param name="response">响应对象</param>
    /// <param name="json">帧内的 JSON 文本</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <remarks>
    ///     SSE 的帧格式是「若干 data: 行 + 一个空行」。不冲缓冲的话，帧会留在 Kestrel 的
    ///     输出缓冲里，客户端看起来像卡住。
    /// </remarks>
    private static async Task WriteFrameAsync(HttpResponse response, string json, CancellationToken cancellationToken)
    {
        await response.WriteAsync($"data: {json}\n\n", cancellationToken);
        // 冲的是响应体这个流：HttpResponse 本身没有 FlushAsync
        await response.Body.FlushAsync(cancellationToken);
    }

    /// <summary>
    ///     把文本切成固定长度的片段
    /// </summary>
    /// <param name="text">待切分的文本</param>
    /// <param name="size">每片的最大字符数</param>
    /// <returns>逐片产出，最后一片可能短于 <paramref name="size" /></returns>
    /// <remarks>
    ///     按 UTF-16 码元切，所以要避开把代理对劈成两半的情况，否则客户端解码出乱码。
    /// </remarks>
    private static IEnumerable<string> Slice(string text, int size)
    {
        for (var index = 0; index < text.Length;)
        {
            var length = Math.Min(size, text.Length - index);
            if (length > 1 && char.IsHighSurrogate(text[index + length - 1]))
                length--;

            yield return text.Substring(index, length);
            index += length;
        }
    }

    /// <summary>
    ///     演示用的 token 粗估
    /// </summary>
    /// <param name="request">客户端请求，为 null 时只估输出侧</param>
    /// <param name="answer">输出文本</param>
    /// <returns>形状正确但数值是估算的用量</returns>
    /// <remarks>
    ///     <b>这里不是计费逻辑</b>。真实 token 数只能由上游 <c>usage</c> 给出，
    ///     按字符数除 4 估出来的值只够让演示页有东西可显示。
    /// </remarks>
    private static ChatUsage EstimateUsage(ChatRequest? request, string answer)
    {
        var completion = (int)Math.Ceiling(answer.Length / 4.0);

        var prompt = 0;
        if (request is not null)
            foreach (var message in request.Messages)
                prompt += (message.Content?.ToString() ?? string.Empty).Length / 4 + 1;

        return new ChatUsage
        {
            PromptTokens = prompt,
            CompletionTokens = completion,
            TotalTokens = prompt + completion
        };
    }
}
