using System.Text.Json.Serialization;

namespace BrainrotApi.Core.Object.DataTransfer.Chat;

/// <summary>
///     Gemini 接口 <c>POST /v1beta/models/{model}:generateContent</c> 的请求
/// </summary>
/// <remarks>
///     对应 new-api: relaykit/dto 的 <c>GeminiChatRequest</c>。
///     方法（流式与否）写在 URL 里，不在请求体中，所以这里没有 <c>stream</c> 字段。
/// </remarks>
public record GeminiChatRequest : ChatBase
{
    /// <summary>
    ///     对话内容
    /// </summary>
    [JsonPropertyName("contents")]
    public List<GeminiChatContent> Contents { get; init; } = [];
}

/// <summary>
///     一轮对话内容
/// </summary>
public record GeminiChatContent : ChatBase
{
    /// <summary>
    ///     角色：user / model
    /// </summary>
    [JsonPropertyName("role")]
    public string Role { get; init; } = "user";

    /// <summary>
    ///     内容片段
    /// </summary>
    [JsonPropertyName("parts")]
    public List<GeminiChatPart> Parts { get; init; } = [];
}

/// <summary>
///     一个内容片段
/// </summary>
public record GeminiChatPart : ChatBase
{
    /// <summary>
    ///     文本
    /// </summary>
    [JsonPropertyName("text")]
    public string Text { get; init; } = string.Empty;
}

/// <summary>
///     Gemini 的响应
/// </summary>
public record GeminiChatResponse : ChatBase
{
    /// <summary>
    ///     候选结果
    /// </summary>
    [JsonPropertyName("candidates")]
    public List<GeminiChatCandidate> Candidates { get; init; } = [];

    /// <summary>
    ///     用量统计，每帧都发且是累计值
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("usageMetadata")]
    public GeminiChatUsage? UsageMetadata { get; init; }

    /// <summary>
    ///     模型版本
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("modelVersion")]
    public string? ModelVersion { get; init; }

    /// <summary>
    ///     流内错误
    /// </summary>
    /// <remarks>
    ///     非流式失败时上游用 4xx / 5xx，错误体照原样透传，不经过本类型；
    ///     但流已经建立之后的失败只能塞进流里，形状是顶层一个 <c>error</c> 对象。
    ///     放在这里是为了让它和正常帧共用一次反序列化，不用先探一遍再解析。
    /// </remarks>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("error")]
    public GeminiError? Error { get; init; }
}

/// <summary>
///     Gemini 的错误详情
/// </summary>
public record GeminiError
{
    /// <summary>
    ///     错误码
    /// </summary>
    [JsonPropertyName("code")]
    public int Code { get; init; }

    /// <summary>
    ///     面向调用方的说明
    /// </summary>
    [JsonPropertyName("message")]
    public string Message { get; init; } = string.Empty;

    /// <summary>
    ///     状态名，例如 <c>INTERNAL</c>
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("status")]
    public string? Status { get; init; }
}

/// <summary>
///     一个候选结果
/// </summary>
public record GeminiChatCandidate : ChatBase
{
    /// <summary>
    ///     序号
    /// </summary>
    [JsonPropertyName("index")]
    public int Index { get; init; }

    /// <summary>
    ///     内容
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("content")]
    public GeminiChatContent? Content { get; init; }

    /// <summary>
    ///     结束原因：STOP / MAX_TOKENS / SAFETY / RECITATION
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("finishReason")]
    public string? FinishReason { get; init; }
}

/// <summary>
///     Gemini 的用量
/// </summary>
/// <remarks>
///     与 OpenAI 的字段名完全不同：<c>promptTokenCount</c> / <c>candidatesTokenCount</c>。
///     同一个对象在流式里会重复出现，且是累计值而不是增量。
/// </remarks>
public record GeminiChatUsage : ChatBase
{
    /// <summary>
    ///     输入 token 数
    /// </summary>
    [JsonPropertyName("promptTokenCount")]
    public int PromptTokenCount { get; init; }

    /// <summary>
    ///     输出 token 数
    /// </summary>
    [JsonPropertyName("candidatesTokenCount")]
    public int CandidatesTokenCount { get; init; }

    /// <summary>
    ///     合计 token 数
    /// </summary>
    [JsonPropertyName("totalTokenCount")]
    public int TotalTokenCount { get; init; }
}
