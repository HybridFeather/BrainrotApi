using System.Text.Json.Serialization;

namespace BrainrotApi.Gateway.Object.DataTransfer.Gateway;

/// <summary>
///     模型列表响应，遵循 OpenAI 原始格式
/// </summary>
/// <remarks>
///     对应 new-api: controller/model.go 的 <c>ListModels</c> 在 OpenAI 协议分支下的输出。
///     注意多了一个 <c>success</c> 字段——上游在标准 OpenAI 格式之外附加了这个标记，
///     客户端一般会忽略，但保持一致避免前端判断逻辑打架。
/// </remarks>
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
    ///     模型名，客户端发请求时原样回传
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
    ///     上游对无法识别创建时间的模型统一用 <c>1626777600</c>（2021-07-21），这里沿用同一个值。
    /// </remarks>
    [JsonPropertyName("created")]
    public long Created { get; init; } = 1626777600;

    /// <summary>
    ///     归属方
    /// </summary>
    /// <remarks>
    ///     上游会按渠道类型推导成 <c>openai</c>、<c>anthropic</c> 之类的名字，查不到时用 <c>custom</c>。
    ///     这里还没接渠道类型推导，统一返回 <c>custom</c>。
    /// </remarks>
    [JsonPropertyName("owned_by")]
    public string OwnedBy { get; init; } = "custom";
}
