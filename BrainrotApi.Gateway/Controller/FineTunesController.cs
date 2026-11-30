using BrainrotApi.Gateway.Service.Gateway;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Mvc;

namespace BrainrotApi.Gateway.Controller;

/// <summary>
///     /v1/fine-tunes 接口
/// </summary>
/// <remarks>
///     对应 new-api: router/relay-router.go 里的 /v1/fine-tunes 路由组。
///     <para>
///         <c>/v1</c> 面走上游契约：路径与方法照抄 OpenAI 等上游，响应不套 <c>BaseResponse</c> 外壳。
///     </para>
///     <para>
///         控制器只做路由与参数传递，业务在 Service。
///     </para>
/// </remarks>
[ApiController]
[Route("v1/fine-tunes")]
public class FineTunesController(FineTunesService service)
{
    /// <summary>
    ///     微调任务列表
    /// </summary>
    /// <param name="request">上游格式请求体</param>
    /// <returns>上游格式响应；当前尚未实现</returns>
    [HttpGet]
    [Route("")]
    public async Task<JsonNode> GetAsync()
        => await service.GetAsync();

    /// <summary>
    ///     创建微调任务
    /// </summary>
    /// <param name="request">上游格式请求体</param>
    /// <returns>上游格式响应；当前尚未实现</returns>
    [HttpPost]
    [Route("")]
    public async Task<JsonNode> CreateAsync(JsonNode request)
        => await service.CreateAsync(request);

    /// <summary>
    ///     查询微调任务
    /// </summary>
    /// <param name="request">上游格式请求体</param>
    /// <returns>上游格式响应；当前尚未实现</returns>
    [HttpGet]
    [Route("{id}")]
    public async Task<JsonNode> InfoAsync(string id)
        => await service.InfoAsync(id);

    /// <summary>
    ///     取消微调任务
    /// </summary>
    /// <param name="request">上游格式请求体</param>
    /// <returns>上游格式响应；当前尚未实现</returns>
    [HttpPost]
    [Route("{id}/cancel")]
    public async Task<JsonNode> CancelAsync(JsonNode request)
        => await service.CancelAsync(request);

    /// <summary>
    ///     微调任务事件
    /// </summary>
    /// <param name="request">上游格式请求体</param>
    /// <returns>上游格式响应；当前尚未实现</returns>
    [HttpGet]
    [Route("{id}/events")]
    public async Task<JsonNode> EventsAsync(string id)
        => await service.EventsAsync(id);
}