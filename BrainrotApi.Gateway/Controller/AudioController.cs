using BrainrotApi.Gateway.Service.Gateway;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Mvc;

namespace BrainrotApi.Gateway.Controller;

/// <summary>
///     /v1/audio 接口
/// </summary>
/// <remarks>
///     对应 new-api: router/relay-router.go 里的 /v1/audio 路由组。
///     <para>
///         <c>/v1</c> 面走上游契约：路径与方法照抄 OpenAI 等上游，响应不套 <c>BaseResponse</c> 外壳。
///     </para>
///     <para>
///         控制器只做路由与参数传递，业务在 Service。
///     </para>
/// </remarks>
[ApiController]
[Route("v1/audio")]
public class AudioController(AudioService service)
{
    /// <summary>
    ///     音频转写
    /// </summary>
    /// <param name="request">上游格式请求体</param>
    /// <returns>上游格式响应；当前尚未实现</returns>
    [HttpPost]
    [Route("transcriptions")]
    public async Task<JsonNode> TranscriptionsAsync(JsonNode request)
        => await service.TranscriptionsAsync(request);

    /// <summary>
    ///     音频翻译
    /// </summary>
    /// <param name="request">上游格式请求体</param>
    /// <returns>上游格式响应；当前尚未实现</returns>
    [HttpPost]
    [Route("translations")]
    public async Task<JsonNode> TranslationsAsync(JsonNode request)
        => await service.TranslationsAsync(request);

    /// <summary>
    ///     语音合成
    /// </summary>
    /// <param name="request">上游格式请求体</param>
    /// <returns>上游格式响应；当前尚未实现</returns>
    [HttpPost]
    [Route("speech")]
    public async Task<JsonNode> SpeechAsync(JsonNode request)
        => await service.SpeechAsync(request);
}
