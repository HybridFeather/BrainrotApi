using BrainrotApi.Gateway.Service.Gateway;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Mvc;

namespace BrainrotApi.Gateway.Controller;

/// <summary>
///     /v1/tools 接口
/// </summary>
/// <remarks>
///     对应 new-api: router/relay-router.go 里的 /v1/tools 路由组。
///     <para>
///         <c>/v1</c> 面走上游契约：路径与方法照抄 OpenAI 等上游，响应不套 <c>BaseResponse</c> 外壳。
///     </para>
///     <para>
///         控制器只做路由与参数传递，业务在 Service。
///     </para>
/// </remarks>
[ApiController]
[Route("v1/tools")]
public class ToolsController(ToolsService service)
{
    /// <summary>
    ///     DeepSeek 风格的搜索工具
    /// </summary>
    /// <param name="request">上游格式请求体</param>
    /// <returns>上游格式响应；当前尚未实现</returns>
    [HttpPost]
    [Route("search")]
    public async Task<JsonNode> SearchAsync(JsonNode request)
        => await service.SearchAsync(request);

    /// <summary>
    ///     DeepSeek 风格的抓取工具
    /// </summary>
    /// <param name="request">上游格式请求体</param>
    /// <returns>上游格式响应；当前尚未实现</returns>
    [HttpPost]
    [Route("fetch")]
    public async Task<JsonNode> FetchAsync(JsonNode request)
        => await service.FetchAsync(request);
}
