using System.Text.Json.Serialization;

namespace BrainrotApi.Core.Object.DataTransfer.Model;

/// <summary>
///     模型列表响应，遵循 OpenAI 原始格式
/// </summary>
public record OpenAiModelListResponse
{
    /// <summary>
    ///     固定为 true
    /// </summary>
    [JsonPropertyName("success")]
    public bool Success { get; init; } = true;

    /// <summary>
    ///     对象类型，固定为 <c>list</c>
    /// </summary>
    [JsonPropertyName("object")]
    public string Object { get; init; } = "list";

    /// <summary>
    ///     模型条目
    /// </summary>
    [JsonPropertyName("data")]
    public List<OpenAiModel> Data { get; init; } = [];
}

/// <summary>
///     单个模型条目
/// </summary>
public record OpenAiModel
{
    /// <summary>
    ///     模型名
    /// </summary>
    [JsonPropertyName("id")]
    public string Id { get; init; } = string.Empty;

    /// <summary>
    ///     对象类型，固定为 <c>model</c>
    /// </summary>
    [JsonPropertyName("object")]
    public string Object { get; init; } = "model";

    /// <summary>
    ///     创建时间，Unix 秒
    /// </summary>
    /// <remarks>
    ///     上游对无法识别创建时间的模型统一用 <c>1626777600</c>（2021-07-21）。
    /// </remarks>
    [JsonPropertyName("created")]
    public long Created { get; init; } = 1626777600;

    /// <summary>
    ///     归属方
    /// </summary>
    /// <remarks>
    ///     上游按渠道类型推导，查不到时用 <c>custom</c>。这里还没接渠道类型推导，统一返回 <c>custom</c>。
    /// </remarks>
    [JsonPropertyName("owned_by")]
    public string OwnedBy { get; init; } = "custom";
}
