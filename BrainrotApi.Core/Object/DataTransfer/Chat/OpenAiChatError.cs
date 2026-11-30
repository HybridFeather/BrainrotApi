using System.Text.Json.Serialization;

namespace BrainrotApi.Core.Object.DataTransfer.Chat;

/// <summary>
///     <c>/v1</c> 面的错误响应外壳
/// </summary>
/// <remarks>
///     对应 new-api: middleware/auth.go 的 <c>abortWithOpenAiMessage</c>。
///     <c>/v1</c> 不套管理面的 <c>BaseResponse</c>，错误按上游形状返回。
///     <c>type</c> 固定为 <c>new_api_error</c>，表示错误来自网关自身。
/// </remarks>
public record OpenAiErrorResponse : ChatBase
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
public record OpenAiError : ChatBase
{
    /// <summary>
    ///     面向调用方的错误说明
    /// </summary>
    [JsonPropertyName("message")]
    public string Message { get; init; } = string.Empty;

    /// <summary>
    ///     错误来源
    /// </summary>
    [JsonPropertyName("type")]
    public string Type { get; init; } = "new_api_error";

    /// <summary>
    ///     具体错误码，没有时为空串
    /// </summary>
    [JsonPropertyName("code")]
    public string Code { get; init; } = string.Empty;
}
