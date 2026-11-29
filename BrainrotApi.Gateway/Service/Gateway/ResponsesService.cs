using System.Text.Json.Nodes;

namespace BrainrotApi.Gateway.Service.Gateway;

/// <summary>
///     /v1/responses 的转发服务
/// </summary>
/// <remarks>
///     对应 new-api: router/relay-router.go 里 /v1/responses 各端点最终调用的转发函数。
///     目前只有骨架，未接入渠道选择、上游调用与用量换算，全部端点显式抛出未实现。
/// </remarks>
public class ResponsesService
{
    /// <summary>
    ///     Responses 协议的 WebSocket 入口
    /// </summary>
    /// <remarks>
    ///     WebSocket 升级，渠道选择发生在首个 create 事件之后
    /// </remarks>
    /// <param name="request">上游格式请求体</param>
    /// <returns>上游格式响应</returns>
    /// <exception cref="NotSupportedException">尚未实现</exception>
    public Task<JsonNode> ResponsesAsync(JsonNode request)
        => throw new NotSupportedException("Responses 协议的 WebSocket 入口尚未实现。");

    /// <summary>
    ///     Responses 压缩
    /// </summary>
    /// <param name="request">上游格式请求体</param>
    /// <returns>上游格式响应</returns>
    /// <exception cref="NotSupportedException">尚未实现</exception>
    public Task<JsonNode> CompactAsync(JsonNode request)
        => throw new NotSupportedException("Responses 压缩尚未实现。");
}
