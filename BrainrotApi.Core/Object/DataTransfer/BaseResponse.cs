using System.Text.Json.Serialization;

namespace BrainrotApi.Core.Object.DataTransfer;

/// <summary>
///     统一响应结构，字段名与 new-api 的响应体一致
/// </summary>
/// <remarks>
///     管理面由 <c>CustomResultFilter</c> 统一套壳，控制器不得自行封装。
///     放在 Core 而不是某个宿主，是因为转发面也有端点复用它（例如按渠道类型列出模型），
///     两个宿主都不能独占这个类型。
/// </remarks>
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
