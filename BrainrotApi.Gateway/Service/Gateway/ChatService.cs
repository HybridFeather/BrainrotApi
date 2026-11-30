using BrainrotApi.Core.Object.DataTransfer.Chat;
using BrainrotApi.Core.Object.DataTransfer.Model;
using BrainrotApi.Gateway.Service.Gateway.Upstream;
using Microsoft.Extensions.Logging;

namespace BrainrotApi.Gateway.Service.Gateway;

/// <summary>
///     Chat 的转发服务
/// </summary>
/// <remarks>
///     对应 new-api: controller/relay.go 的 <c>ChatCompletion</c> 里「选渠道」那一段。
///     <para>
///         当前的渠道选择是**按模型名硬匹配**：<c>openai-old</c> / <c>openai-new</c> / <c>claude</c> /
///         <c>gemini</c> 各走一条假协议，对照关系直接写在 <see cref="CompletionsAsync" /> 的 switch 里。
///         真实实现要按分组的 abilities 表查渠道，那一步等数据库接回来后才有。
///     </para>
///     <para>
///         这里只负责三件事：选上游、把上游名字写进响应头（演示用）、交给适配器转发。
///         协议差异全部在适配器内部，客户端永远只看到 OpenAI 形状。
///     </para>
/// </remarks>
public class ChatService(
    ILogger<ChatService> logger,
    IHttpContextAccessor httpContextAccessor,
    OpenAiOldUpstream openAiOld,
    OpenAiNewUpstream openAiNew,
    ClaudeUpstream claude,
    GeminiUpstream gemini)
{
    /// <summary>
    ///     可用的模型名，只用于错误提示，须与 <see cref="CompletionsAsync" /> 的 switch 保持一致
    /// </summary>
    private const string SupportedModels = "openai-old、openai-new、claude、gemini";

    /// <summary>
    ///     处理一次 Chat Completions 请求
    /// </summary>
    /// <param name="request">客户端请求</param>
    /// <returns>响应写完即完成</returns>
    public async Task CompletionsAsync(ChatGptRequest request)
    {
        var http = httpContextAccessor.HttpContext
            ?? throw new InvalidOperationException("当前请求没有 HttpContext，无法写出响应。");

        // 模型名 → 上游协议。大小写敏感，与各家真实 API 的行为一致。
        IUpstream? upstream = request.Model switch
        {
            "openai-old" => openAiOld,
            "openai-new" => openAiNew,
            "claude" => claude,
            "gemini" => gemini,
            _ => null
        };

        if (upstream is null)
        {
            logger.LogWarning("未知模型：{Model}，可用模型 {Available}", request.Model, SupportedModels);

            await OpenAiStreamWriter.WriteErrorAsync(http.Response, StatusCodes.Status400BadRequest,
                $"不支持的模型 {request.Model}。可用模型：{SupportedModels}。", http.RequestAborted);
            return;
        }

        logger.LogDebug("模型 {Model} 走上游 {Upstream}，流式 {Stream}",
            request.Model, upstream.Name, request.Stream);

        // 演示用：让客户端能看出这一条是谁回的。真实网关不会暴露这个。
        http.Response.Headers["X-Mock-Upstream"] = upstream.Name;

        await upstream.RelayAsync(request, http.Response, http.RequestAborted);
    }
}
