using System.Text.Json.Serialization;

namespace BrainrotApi.Gateway.Object.DataTransfer.Gateway;

/// <summary>
///     <c>/v1</c> 面的错误响应外壳
/// </summary>
/// <remarks>
///     对应 new-api: middleware/auth.go 的 <c>abortWithOpenAiMessage</c>。
///     <c>/v1</c> 不套管理面的 <c>BaseResponse</c>，错误按上游形状返回：
///     <c>{ "error": { "message": "...", "type": "new_api_error", "code": "..." } }</c>。
///     <para>
///         <c>type</c> 固定为 <c>new_api_error</c>，不是 OpenAI 的 <c>invalid_request_error</c> 之类——
///         这是上游用来说明"错误来自网关自身"的标记。
///     </para>
/// </remarks>
public record OpenAiErrorResponse
{
    /// <summary>
    ///     错误详情
    /// </summary>
    [JsonPropertyName("error")]
    public OpenAiError Error { get; init; } = new();
}

/// <summary>
///     错误详情
/// </summary>
public record OpenAiError
{
    /// <summary>
    ///     面向调用方的错误说明
    /// </summary>
    [JsonPropertyName("message")]
    public string Message { get; init; } = string.Empty;

    /// <summary>
    ///     错误来源，网关自身产生的固定为 <c>new_api_error</c>
    /// </summary>
    [JsonPropertyName("type")]
    public string Type { get; init; } = "new_api_error";

    /// <summary>
    ///     可选的具体错误码，没有时为空串
    /// </summary>
    [JsonPropertyName("code")]
    public string Code { get; init; } = string.Empty;
}
