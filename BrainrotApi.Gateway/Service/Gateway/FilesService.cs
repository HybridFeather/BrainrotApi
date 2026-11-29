using System.Text.Json.Nodes;

namespace BrainrotApi.Gateway.Service.Gateway;

/// <summary>
///     /v1/files 的转发服务
/// </summary>
/// <remarks>
///     对应 new-api: router/relay-router.go 里 /v1/files 各端点最终调用的转发函数。
///     目前只有骨架，未接入渠道选择、上游调用与用量换算，全部端点显式抛出未实现。
/// </remarks>
public class FilesService
{
    /// <summary>
    ///     文件列表
    /// </summary>
    /// <remarks>
    ///     上游明确未实现
    /// </remarks>
    /// <param name="request">上游格式请求体</param>
    /// <returns>上游格式响应</returns>
    /// <exception cref="NotSupportedException">尚未实现</exception>
    public Task<JsonNode> ListAsync(JsonNode request)
        => throw new NotSupportedException("文件列表尚未实现。");

    /// <summary>
    ///     上传文件
    /// </summary>
    /// <remarks>
    ///     上游明确未实现
    /// </remarks>
    /// <param name="request">上游格式请求体</param>
    /// <returns>上游格式响应</returns>
    /// <exception cref="NotSupportedException">尚未实现</exception>
    public Task<JsonNode> CreateAsync(JsonNode request)
        => throw new NotSupportedException("上传文件尚未实现。");

    /// <summary>
    ///     删除文件
    /// </summary>
    /// <remarks>
    ///     上游明确未实现
    /// </remarks>
    /// <param name="request">上游格式请求体</param>
    /// <returns>上游格式响应</returns>
    /// <exception cref="NotSupportedException">尚未实现</exception>
    public Task<JsonNode> DeleteAsync(JsonNode request)
        => throw new NotSupportedException("删除文件尚未实现。");

    /// <summary>
    ///     下载文件内容
    /// </summary>
    /// <remarks>
    ///     上游明确未实现
    /// </remarks>
    /// <param name="request">上游格式请求体</param>
    /// <returns>上游格式响应</returns>
    /// <exception cref="NotSupportedException">尚未实现</exception>
    public Task<JsonNode> ContentAsync(JsonNode request)
        => throw new NotSupportedException("下载文件内容尚未实现。");
}
