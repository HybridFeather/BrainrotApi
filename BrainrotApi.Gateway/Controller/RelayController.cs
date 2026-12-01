using BrainrotApi.Core.Object.DataTransfer.Model;
using BrainrotApi.Gateway.Service.Gateway;
using Microsoft.AspNetCore.Mvc;

namespace BrainrotApi.Gateway.Controller;

/// <summary>
///     <c>/v1</c> 面已经实现的转发入口
/// </summary>
/// <remarks>
///     与 <see cref="NotImplementedController" /> 的分工是「已实现 / 未实现」，不是按业务域划的：
///     一条端点写完就从那边搬过来，路由不用改，因为两者继承同一个 <c>/v1</c> 前缀。
///     <para>
///         <c>/v1/chat/completions</c> 另有 <see cref="ChatController" />，
///         因为它是流式的：响应由 Service 直接写进 <see cref="HttpResponse" />，
///         不经过 MVC 的序列化。
///     </para>
/// </remarks>
public class RelayController(ModelsService modelsService) : V1ControllerBase
{
    /// <summary>
    ///     列出当前令牌可用的模型
    /// </summary>
    /// <returns>OpenAI 格式的模型列表</returns>
    [HttpGet]
    [Route("models")]
    public async Task<OpenAiModelListResponse> ModelsAsync()
        => await modelsService.ModelsAsync();
}
