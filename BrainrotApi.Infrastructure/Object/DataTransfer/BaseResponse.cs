using System.Text.Json.Serialization;

namespace BrainrotApi.Infrastructure.Object.DataTransfer;

/// <summary>
///     统一响应结构，由 CustomResultFilter 包装，控制器不得自行封装
/// </summary>
public record BaseResponse<T>
{
    /// <summary>
    ///     是否成功
    /// </summary>
    [JsonPropertyName("success")]
    public bool Success { get; init; }

    /// <summary>
    ///     响应信息
    /// </summary>
    [JsonPropertyName("message")]
    public string Message { get; init; } = string.Empty;

    /// <summary>
    ///     响应数据
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("data")]
    public T? Data { get; init; }
}
