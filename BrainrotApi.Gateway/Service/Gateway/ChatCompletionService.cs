using BrainrotApi.Gateway.Object.DataTransfer.Gateway;
using Microsoft.Extensions.Logging;

namespace BrainrotApi.Gateway.Service.Gateway;

/// <summary>
///     Chat Completions 的转发服务
/// </summary>
/// <remarks>
///     对应 new-api: controller/relay.go 的 <c>ChatCompletion</c> 加 relay/*_handler.go 的主链路。
///     <para>
///         目前只有骨架：不选渠道、不发上游请求、不算用量，直接返回一个空响应，
///         用来把「路由 → 控制器 → 服务 → DTO」的链路先立起来。
///     </para>
///     <para>
///         后续要补的顺序（每一步都单独验证）：解析模型与分组 → 选渠道 → 构造上游请求 →
///         发送并读取响应 → 换算用量 → 写消费日志。
///     </para>
/// </remarks>
/// <param name="logger">日志器</param>
public class ChatCompletionService(ILogger<ChatCompletionService> logger)
{
    /// <summary>
    ///     处理一次 Chat Completions 请求
    /// </summary>
    /// <param name="request">客户端请求</param>
    /// <returns>占位响应，尚未包含任何真实生成结果</returns>
    public Task<ChatCompletionResponse> CreateAsync(ChatCompletionRequest request)
    {
        logger.LogDebug("收到 Chat Completions 请求：{Model}，{Count} 条消息", request.Model, request.Messages.Count);

        // 流式响应是 SSE，形状与 JSON 完全不同，在没有实现之前必须显式失败而不是返回空 JSON
        if (request.Stream)
            throw new NotSupportedException("流式响应尚未实现：stream=true 需要 SSE 响应管线。");

        return Task.FromResult(new ChatCompletionResponse
        {
            Id = string.Empty,
            Object = "chat.completion",
            Created = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
            Model = request.Model,
            Choices = [],
            Usage = null
        });
    }
}
