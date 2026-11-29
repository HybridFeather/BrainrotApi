using System.Text.Json.Nodes;

namespace BrainrotApi.Gateway.Service.Gateway;

/// <summary>
///     /v1/fine-tunes 的转发服务
/// </summary>
/// <remarks>
///     对应 new-api: router/relay-router.go 里 /v1/fine-tunes 各端点最终调用的转发函数。
///     目前只有骨架，未接入渠道选择、上游调用与用量换算，全部端点显式抛出未实现。
/// </remarks>
public class FineTunesService
{
    /// <summary>
    ///     微调任务列表
    /// </summary>
    /// <remarks>
    ///     上游明确未实现
    /// </remarks>
    /// <param name="request">上游格式请求体</param>
    /// <returns>上游格式响应</returns>
    /// <exception cref="NotSupportedException">尚未实现</exception>
    public Task<JsonNode> ListAsync(JsonNode request)
        => throw new NotSupportedException("微调任务列表尚未实现。");

    /// <summary>
    ///     创建微调任务
    /// </summary>
    /// <remarks>
    ///     上游明确未实现
    /// </remarks>
    /// <param name="request">上游格式请求体</param>
    /// <returns>上游格式响应</returns>
    /// <exception cref="NotSupportedException">尚未实现</exception>
    public Task<JsonNode> CreateAsync(JsonNode request)
        => throw new NotSupportedException("创建微调任务尚未实现。");

    /// <summary>
    ///     查询微调任务
    /// </summary>
    /// <remarks>
    ///     上游明确未实现
    /// </remarks>
    /// <param name="request">上游格式请求体</param>
    /// <returns>上游格式响应</returns>
    /// <exception cref="NotSupportedException">尚未实现</exception>
    public Task<JsonNode> InfoAsync(JsonNode request)
        => throw new NotSupportedException("查询微调任务尚未实现。");

    /// <summary>
    ///     取消微调任务
    /// </summary>
    /// <remarks>
    ///     上游明确未实现
    /// </remarks>
    /// <param name="request">上游格式请求体</param>
    /// <returns>上游格式响应</returns>
    /// <exception cref="NotSupportedException">尚未实现</exception>
    public Task<JsonNode> CancelAsync(JsonNode request)
        => throw new NotSupportedException("取消微调任务尚未实现。");

    /// <summary>
    ///     微调任务事件
    /// </summary>
    /// <remarks>
    ///     上游明确未实现
    /// </remarks>
    /// <param name="request">上游格式请求体</param>
    /// <returns>上游格式响应</returns>
    /// <exception cref="NotSupportedException">尚未实现</exception>
    public Task<JsonNode> EventsAsync(JsonNode request)
        => throw new NotSupportedException("微调任务事件尚未实现。");
}
