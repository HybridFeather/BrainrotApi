using System.Text.Json;
using System.Text.Json.Nodes;
using BrainrotApi.Core.Serialization;
using BrainrotApi.Core.Object.DataTransfer.Chat;
using BrainrotApi.Core.Object.DataTransfer.Model;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;

namespace BrainrotApi.Gateway.Service.Gateway.Upstream;

/// <summary>
///     面向客户端写 OpenAI <c>chat/completions</c> 格式的 SSE
/// </summary>
/// <remarks>
///     上游有四条不同的协议，客户端只认这一种。所有适配器都通过它输出，
///     保证「客户端看到的形状」只有一个来源。
///     <para>
///         写出的帧序列固定为：<c>role</c> 首帧 → 若干 <c>content</c> 增量帧 →
///         <c>finish_reason</c> 帧 → <c>usage</c> 帧 → <c>data: [DONE]</c>。
///     </para>
/// </remarks>
public sealed class OpenAiStreamWriter
{
    /// <summary>
    ///     与全站一致的序列化选项
    /// </summary>
    private static readonly JsonSerializerOptions JsonOptions = JsonSetup.CreateDefault();

    private readonly HttpResponse _response;
    private readonly string _model;
    private readonly string _id = $"chatcmpl-{Guid.NewGuid():N}";
    private readonly long _created = DateTimeOffset.UtcNow.ToUnixTimeSeconds();

    /// <summary>
    ///     创建一个写出器
    /// </summary>
    /// <param name="response">客户端响应</param>
    /// <param name="model">对外声称的模型名，用客户端请求的那个</param>
    public OpenAiStreamWriter(HttpResponse response, string model)
    {
        _response = response;
        _model = model;
    }

    /// <summary>
    ///     切到 SSE 并写出首帧
    /// </summary>
    /// <param name="cancellationToken">取消令牌</param>
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        _response.StatusCode = StatusCodes.Status200OK;
        _response.ContentType = "text/event-stream; charset=utf-8";
        _response.Headers.CacheControl = "no-cache";
        _response.Headers["X-Accel-Buffering"] = "no";

        if (_response.HttpContext.Features.Get<IHttpResponseBodyFeature>() is { } bodyFeature)
            bodyFeature.DisableBuffering();

        await _response.StartAsync(cancellationToken);

        await FrameAsync(new JsonObject { ["role"] = "assistant", ["content"] = string.Empty },
            null, null, cancellationToken);
    }

    /// <summary>
    ///     写一帧内容增量
    /// </summary>
    /// <param name="text">增量文本</param>
    /// <param name="cancellationToken">取消令牌</param>
    public Task DeltaAsync(string text, CancellationToken cancellationToken)
        => string.IsNullOrEmpty(text)
            ? Task.CompletedTask
            : FrameAsync(new JsonObject { ["content"] = text }, null, null, cancellationToken);

    /// <summary>
    ///     收尾：结束原因帧 + 用量帧 + <c>[DONE]</c>
    /// </summary>
    /// <param name="finishReason">映射后的结束原因，null 时按 <c>stop</c> 处理</param>
    /// <param name="usage">用量，可能为 null（上游没给）</param>
    /// <param name="cancellationToken">取消令牌</param>
    public async Task FinishAsync(string? finishReason, ChatGptUsage? usage, CancellationToken cancellationToken)
    {
        await FrameAsync(new JsonObject(), finishReason ?? "stop", null, cancellationToken);

        if (usage is not null) await FrameAsync(null, null, usage, cancellationToken);

        await _response.WriteAsync("data: [DONE]\n\n", cancellationToken);
        await _response.Body.FlushAsync(cancellationToken);
    }

    /// <summary>
    ///     写一帧 <c>chat.completion.chunk</c>
    /// </summary>
    /// <param name="delta">增量内容；为 null 时不写 choices</param>
    /// <param name="finishReason">结束原因</param>
    /// <param name="usage">用量，非 null 时 choices 为空数组</param>
    /// <param name="cancellationToken">取消令牌</param>
    private async Task FrameAsync(JsonObject? delta, string? finishReason, ChatGptUsage? usage,
        CancellationToken cancellationToken)
    {
        var chunk = new JsonObject
        {
            ["id"] = _id,
            ["object"] = "chat.completion.chunk",
            ["created"] = _created,
            ["model"] = _model,
            ["choices"] = delta is null
                ? new JsonArray()
                : new JsonArray(new JsonObject
                {
                    ["index"] = 0,
                    ["delta"] = delta,
                    ["finish_reason"] = finishReason
                })
        };

        if (usage is not null)
            chunk["usage"] = new JsonObject
            {
                ["prompt_tokens"] = usage.PromptTokens,
                ["completion_tokens"] = usage.CompletionTokens,
                ["total_tokens"] = usage.TotalTokens
            };

        await _response.WriteAsync($"data: {chunk.ToJsonString(JsonOptions)}\n\n", cancellationToken);
        await _response.Body.FlushAsync(cancellationToken);
    }

    /// <summary>
    ///     写一个流内错误帧
    /// </summary>
    /// <param name="response">客户端响应</param>
    /// <param name="message">错误说明</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <remarks>
    ///     流已经开始，状态码早发出去了，只能按 OpenAI 的约定往流里补一帧错误再结束，
    ///     并且**不能**再发 <c>[DONE]</c>——那会让客户端以为正常收尾。
    /// </remarks>
    public static async Task WriteStreamErrorAsync(HttpResponse response, string message,
        CancellationToken cancellationToken)
    {
        var body = new OpenAiErrorResponse
        {
            Error = new OpenAiError { Message = message, Type = "server_error", Code = "upstream_error" }
        };

        await response.WriteAsync($"data: {JsonSerializer.Serialize(body, JsonOptions)}\n\n", cancellationToken);
        await response.Body.FlushAsync(cancellationToken);
    }

    /// <summary>
    ///     写非流式的完整响应
    /// </summary>
    /// <param name="response">客户端响应</param>
    /// <param name="body">已经被转换成 OpenAI 形状的响应</param>
    /// <param name="cancellationToken">取消令牌</param>
    public static async Task WriteWholeAsync(HttpResponse response, ChatGptResponse body,
        CancellationToken cancellationToken)
    {
        response.StatusCode = StatusCodes.Status200OK;
        response.ContentType = "application/json; charset=utf-8";
        await response.WriteAsync(JsonSerializer.Serialize(body, JsonOptions), cancellationToken);
    }

    /// <summary>
    ///     写一个网关自身的错误（OpenAI 错误形状）
    /// </summary>
    /// <param name="response">客户端响应</param>
    /// <param name="statusCode">HTTP 状态码</param>
    /// <param name="message">错误说明</param>
    /// <param name="cancellationToken">取消令牌</param>
    public static async Task WriteErrorAsync(HttpResponse response, int statusCode, string message,
        CancellationToken cancellationToken)
    {
        response.StatusCode = statusCode;
        response.ContentType = "application/json; charset=utf-8";

        var body = new OpenAiErrorResponse { Error = new OpenAiError { Message = message } };
        await response.WriteAsync(JsonSerializer.Serialize(body, JsonOptions), cancellationToken);
    }
}
