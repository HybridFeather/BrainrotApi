using BrainrotApi.Gateway.Service.Gateway;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Mvc;

namespace BrainrotApi.Gateway.Controller;

/// <summary>
///     /v1/files 接口
/// </summary>
/// <remarks>
///     对应 new-api: router/relay-router.go 里的 /v1/files 路由组。
///     <para>
///         <c>/v1</c> 面走上游契约：路径与方法照抄 OpenAI 等上游，响应不套 <c>BaseResponse</c> 外壳。
///     </para>
///     <para>
///         控制器只做路由与参数传递，业务在 Service。
///     </para>
/// </remarks>
[ApiController]
[Route("v1/files")]
public class FilesController(FilesService service)
{
    /// <summary>
    ///     文件列表
    /// </summary>
    /// <param name="request">上游格式请求体</param>
    /// <returns>上游格式响应；当前尚未实现</returns>
    [HttpGet]
    [Route("")]
    public Task<JsonNode> ListAsync(JsonNode request)
        => service.ListAsync(request);

    /// <summary>
    ///     上传文件
    /// </summary>
    /// <param name="request">上游格式请求体</param>
    /// <returns>上游格式响应；当前尚未实现</returns>
    [HttpPost]
    [Route("")]
    public Task<JsonNode> CreateAsync(JsonNode request)
        => service.CreateAsync(request);

    /// <summary>
    ///     删除文件
    /// </summary>
    /// <param name="request">上游格式请求体</param>
    /// <returns>上游格式响应；当前尚未实现</returns>
    [HttpDelete]
    [Route("{id}")]
    public Task<JsonNode> DeleteAsync(JsonNode request)
        => service.DeleteAsync(request);

    /// <summary>
    ///     下载文件内容
    /// </summary>
    /// <param name="request">上游格式请求体</param>
    /// <returns>上游格式响应；当前尚未实现</returns>
    [HttpGet]
    [Route("{id}/content")]
    public Task<JsonNode> ContentAsync(JsonNode request)
        => service.ContentAsync(request);
}
