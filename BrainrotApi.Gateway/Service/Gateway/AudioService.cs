using System.Text.Json.Nodes;

namespace BrainrotApi.Gateway.Service.Gateway;

/// <summary>
///     /v1/audio 的转发服务
/// </summary>
/// <remarks>
///     对应 new-api: router/relay-router.go 里 /v1/audio 各端点最终调用的转发函数。
///     目前只有骨架，未接入渠道选择、上游调用与用量换算，全部端点显式抛出未实现。
/// </remarks>
public class AudioService
{
    /// <summary>
    ///     音频转写
    /// </summary>
    /// <param name="request">上游格式请求体</param>
    /// <returns>上游格式响应</returns>
    /// <exception cref="NotSupportedException">尚未实现</exception>
    public Task<JsonNode> TranscriptionsAsync(JsonNode request)
        => throw new NotSupportedException("音频转写尚未实现。");

    /// <summary>
    ///     音频翻译
    /// </summary>
    /// <param name="request">上游格式请求体</param>
    /// <returns>上游格式响应</returns>
    /// <exception cref="NotSupportedException">尚未实现</exception>
    public Task<JsonNode> TranslationsAsync(JsonNode request)
        => throw new NotSupportedException("音频翻译尚未实现。");

    /// <summary>
    ///     语音合成
    /// </summary>
    /// <param name="request">上游格式请求体</param>
    /// <returns>上游格式响应</returns>
    /// <exception cref="NotSupportedException">尚未实现</exception>
    public Task<JsonNode> SpeechAsync(JsonNode request)
        => throw new NotSupportedException("语音合成尚未实现。");
}
