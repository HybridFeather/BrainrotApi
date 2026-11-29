using BrainrotApi.Gateway.Service.Gateway;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Mvc;

namespace BrainrotApi.Gateway.Controller;

/// <summary>
///     /v1/responses 接口
/// </summary>
/// <remarks>
///     对应 new-api: router/relay-router.go 里的 /v1/responses 路由组。
///     <para>
///         <c>/v1</c> 面走上游契约：路径与方法照抄 OpenAI 等上游，响应不套 <c>BaseResponse</c> 外壳。
///     </para>
///     <para>
///         控制器只做路由与参数传递，业务在 Service。
///     </para>
/// </remarks>
[ApiController]
[Route("v1/responses")]
public class ResponsesController(ResponsesService service)
{
    /// <summary>
    ///     Responses 协议的 WebSocket 入口
    /// </summary>
    /// <param name="request">上游格式请求体</param>
    /// <returns>上游格式响应；当前尚未实现</returns>
    [HttpGet]
    [Route("")]
    public Task<JsonNode> ResponsesAsync(JsonNode request)
        => service.ResponsesAsync(request);

    /// <summary>
    ///     Responses 压缩
    /// </summary>
    /// <param name="request">上游格式请求体</param>
    /// <returns>上游格式响应；当前尚未实现</returns>
    [HttpPost]
    [Route("compact")]
    public Task<JsonNode> CompactAsync(JsonNode request)
        => service.CompactAsync(request);
}
