using BrainrotApi.Gateway.Service.Gateway;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Mvc;

namespace BrainrotApi.Gateway.Controller;

/// <summary>
///     /v1/models 接口
/// </summary>
/// <remarks>
///     对应 new-api: router/relay-router.go 里的 /v1/models 路由组。
///     <para>
///         <c>/v1</c> 面走上游契约：路径与方法照抄 OpenAI 等上游，响应不套 <c>BaseResponse</c> 外壳。
///     </para>
///     <para>
///         控制器只做路由与参数传递，业务在 Service。
///     </para>
/// </remarks>
[ApiController]
[Route("v1/models")]
public class ModelsController(ModelsService service)
{
    /// <summary>
    ///     列出当前令牌可用的模型
    /// </summary>
    /// <param name="request">上游格式请求体</param>
    /// <returns>上游格式响应；当前尚未实现</returns>
    [HttpGet]
    [Route("")]
    public Task<JsonNode> ModelsAsync(JsonNode request)
        => service.ModelsAsync(request);

    /// <summary>
    ///     查询单个模型的信息
    /// </summary>
    /// <param name="request">上游格式请求体</param>
    /// <returns>上游格式响应；当前尚未实现</returns>
    [HttpGet]
    [Route("{model}")]
    public Task<JsonNode> ModelAsync(JsonNode request)
        => service.ModelAsync(request);

    /// <summary>
    ///     Gemini 风格的模型转发入口
    /// </summary>
    /// <param name="request">上游格式请求体</param>
    /// <returns>上游格式响应；当前尚未实现</returns>
    [HttpPost]
    [Route("{*path}")]
    public Task<JsonNode> RelayAsync(JsonNode request)
        => service.RelayAsync(request);

    /// <summary>
    ///     删除模型
    /// </summary>
    /// <param name="request">上游格式请求体</param>
    /// <returns>上游格式响应；当前尚未实现</returns>
    [HttpDelete]
    [Route("{model}")]
    public Task<JsonNode> DeleteModelAsync(JsonNode request)
        => service.DeleteModelAsync(request);
}
