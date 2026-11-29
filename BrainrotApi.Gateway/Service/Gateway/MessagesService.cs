using System.Text.Json.Nodes;

namespace BrainrotApi.Gateway.Service.Gateway;

/// <summary>
///     /v1/messages 的转发服务
/// </summary>
/// <remarks>
///     对应 new-api: router/relay-router.go 里 /v1/messages 各端点最终调用的转发函数。
///     目前只有骨架，未接入渠道选择、上游调用与用量换算，全部端点显式抛出未实现。
/// </remarks>
public class MessagesService
{
    /// <summary>
    ///     Claude 消息接口
    /// </summary>
    /// <param name="request">上游格式请求体</param>
    /// <returns>上游格式响应</returns>
    /// <exception cref="NotSupportedException">尚未实现</exception>
    public Task<JsonNode> MessagesAsync(JsonNode request)
        => throw new NotSupportedException("Claude 消息接口尚未实现。");
}
