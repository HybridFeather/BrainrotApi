using BrainrotApi.Core.Object.DataTransfer.Model;
using BrainrotApi.Gateway.Service.Gateway;
using Microsoft.AspNetCore.Mvc;

namespace BrainrotApi.Gateway.Controller;

/// <summary>
///     <c>/v1</c> 面已经实现的转发入口
/// </summary>
public class RelayController(ModelsService modelsService) : ControllerBase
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
