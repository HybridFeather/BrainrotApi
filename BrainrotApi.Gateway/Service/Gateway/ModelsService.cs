using System.Text.Json.Nodes;

namespace BrainrotApi.Gateway.Service.Gateway;

/// <summary>
///     /v1/models 的转发服务
/// </summary>
/// <remarks>
///     对应 new-api: router/relay-router.go 里 /v1/models 各端点最终调用的转发函数。
///     目前只有骨架，未接入渠道选择、上游调用与用量换算，全部端点显式抛出未实现。
/// </remarks>
public class ModelsService
{
    /// <summary>
    ///     列出当前令牌可用的模型
    /// </summary>
    /// <remarks>
    ///     按请求头判断协议：x-api-key 走 Claude，x-goog-api-key 或 query 里的 key 走 Gemini，否则 OpenAI
    /// </remarks>
    /// <param name="request">上游格式请求体</param>
    /// <returns>上游格式响应</returns>
    /// <exception cref="NotSupportedException">尚未实现</exception>
    public Task<JsonNode> ModelsAsync(JsonNode request)
        => throw new NotSupportedException("列出当前令牌可用的模型尚未实现。");

    /// <summary>
    ///     查询单个模型的信息
    /// </summary>
    /// <param name="request">上游格式请求体</param>
    /// <returns>上游格式响应</returns>
    /// <exception cref="NotSupportedException">尚未实现</exception>
    public Task<JsonNode> ModelAsync(JsonNode request)
        => throw new NotSupportedException("查询单个模型的信息尚未实现。");

    /// <summary>
    ///     Gemini 风格的模型转发入口
    /// </summary>
    /// <remarks>
    ///     上游把该路径当作转发端点，按 Gemini 协议格式处理
    /// </remarks>
    /// <param name="request">上游格式请求体</param>
    /// <returns>上游格式响应</returns>
    /// <exception cref="NotSupportedException">尚未实现</exception>
    public Task<JsonNode> RelayAsync(JsonNode request)
        => throw new NotSupportedException("Gemini 风格的模型转发入口尚未实现。");

    /// <summary>
    ///     删除模型
    /// </summary>
    /// <remarks>
    ///     上游明确未实现，固定返回未实现错误
    /// </remarks>
    /// <param name="request">上游格式请求体</param>
    /// <returns>上游格式响应</returns>
    /// <exception cref="NotSupportedException">尚未实现</exception>
    public Task<JsonNode> DeleteModelAsync(JsonNode request)
        => throw new NotSupportedException("删除模型尚未实现。");
}
