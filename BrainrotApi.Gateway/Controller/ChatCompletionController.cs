using BrainrotApi.Gateway.Object.DataTransfer.Gateway;
using BrainrotApi.Gateway.Service.Gateway;
using Microsoft.AspNetCore.Mvc;

namespace BrainrotApi.Gateway.Controller;

/// <summary>
///     Chat Completions 转发接口
/// </summary>
/// <remarks>
///     对应 new-api: router/relay-router.go 里 <c>relayV1Router</c> 的 <c>POST /v1/chat/completions</c>。
///     <para>
///         <c>/v1</c> 面走上游契约：路径与方法照抄 OpenAI，响应**不套** <c>BaseResponse</c> 外壳，
///         所以网关宿主不注册管理面那两个响应过滤器。
///     </para>
///     <para>
///         控制只做路由与参数传递，不写业务逻辑。
///     </para>
/// </remarks>
/// <param name="chatCompletionService">转发服务</param>
[ApiController]
public class ChatCompletionController(ChatCompletionService chatCompletionService)
{
    /// <summary>
    ///     创建一次对话补全
    /// </summary>
    /// <param name="request">OpenAI 格式请求</param>
    /// <returns>OpenAI 格式响应；流式模式尚未实现</returns>
    [HttpPost]
    [Route("v1/chat/completions")]
    public Task<ChatCompletionResponse> CreateAsync(ChatCompletionRequest request)
        => chatCompletionService.CreateAsync(request);
}
