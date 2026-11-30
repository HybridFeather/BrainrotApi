using BrainrotApi.Gateway.Object.DataTransfer.Gateway;
using BrainrotApi.Gateway.Service.Gateway;
using Microsoft.AspNetCore.Mvc;

namespace BrainrotApi.Gateway.Controller;

/// <summary>
///     Chat 接口
/// </summary>
/// <remarks>
///     对应 new-api: router/relay-router.go 里 <c>relayV1Router</c> 的 <c>POST /v1/chat/completions</c>。
///     <para>
///         <c>/v1</c> 面走上游契约：路径与方法照抄 OpenAI，响应**不套** <c>BaseResponse</c> 外壳，
///         所以网关宿主不注册管理面那两个响应过滤器。
///     </para>
///     <para>
///         控制器只做路由与参数传递，不写业务逻辑。
///     </para>
/// </remarks>
[ApiController]
[Route("v1/chat")]
public class ChatController(ChatService service, IHttpContextAccessor httpContextAccessor)
{
    /// <summary>
    ///     创建一次对话补全
    /// </summary>
    /// <param name="request">OpenAI 格式请求</param>
    /// <returns>响应写完即完成</returns>
    /// <remarks>
    ///     返回类型是 <see cref="Task" /> 而不是 <c>Task&lt;T&gt;</c>：响应体由 Service 直接写进
    ///     <c>HttpResponse</c>，MVC 不再插手序列化。流式响应根本不会「返回一个对象」，
    ///     它是一边收一边写；非流式分支也要保留原样透传上游字节的能力，同样不能经过输出格式器。
    /// </remarks>
    [HttpPost]
    [Route("completions")]
    public Task CompletionsAsync(ChatRequest request)
    {
        var http = httpContextAccessor.HttpContext
                   ?? throw new InvalidOperationException("当前请求没有 HttpContext，无法写出响应。");

        return service.CompletionsAsync(request, http);
    }
}
