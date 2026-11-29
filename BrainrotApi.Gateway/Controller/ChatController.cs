using BrainrotApi.Gateway.Object.DataTransfer.Gateway;
using BrainrotApi.Gateway.Service.Gateway;
using Microsoft.AspNetCore.Mvc;

namespace BrainrotApi.Gateway.Controller;

/// <summary>
///     Chat Completions 转发接口
/// </summary>
/// <param name="service">转发服务</param>
[ApiController]
public class ChatController(ChatService service)
{
    /// <summary>
    ///     创建一次对话补全
    /// </summary>
    /// <param name="request">OpenAI 格式请求</param>
    /// <returns>OpenAI 格式响应；流式模式尚未实现</returns>
    [HttpPost]
    [Route("v1/chat/completions")]
    public Task<ChatResponse> CreateAsync(ChatRequest request)
        => service.CreateAsync(request);
}
