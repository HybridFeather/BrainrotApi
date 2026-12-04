using System.Text.Json.Serialization;

namespace BrainrotApi.Core.Object.DataTransfer;

/// <summary>
/// 统一响应结构，字段名与 new-api 的响应体一致
/// </summary>
public record BaseResponse<T>
{
    /// <summary>
    /// 是否成功
    /// </summary>
    [JsonPropertyName("success")]
    public bool Success { get; init; }

    /// <summary>
    /// 响应信息
    /// </summary>
    [JsonPropertyName("message")]
    public string Message { get; init; } = string.Empty;

    /// <summary>
    /// 响应数据
    /// </summary>
    [JsonPropertyName("data")]
    public T? Data { get; init; }
}
