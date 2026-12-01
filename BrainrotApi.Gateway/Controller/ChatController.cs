using BrainrotApi.Core.Object.DataTransfer.Chat;
using BrainrotApi.Core.Object.DataTransfer.Model;
using BrainrotApi.Gateway.Service.Gateway;
using Microsoft.AspNetCore.Mvc;

namespace BrainrotApi.Gateway.Controller;

/// <summary>
///     Chat 接口
/// </summary>
public class ChatController(ChatService service) : V1ControllerBase
{
    /// <summary>
    ///     创建一次对话补全
    /// </summary>
    /// <param name="request">OpenAI 格式请求</param>
    /// <returns>响应写完即完成</returns>
    [HttpPost]
    [Route("chat/completions")]
    public async Task CompletionsAsync(ChatGptRequest request)
    {
        await service.CompletionsAsync(request);
    }
}
