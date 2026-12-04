using System.Text.Json.Serialization;

namespace BrainrotApi.Core.Object.DataTransfer.Chat;

/// <summary>
/// Gemini 接口 <c>POST /v1beta/models/{model}:generateContent</c> 的请求
/// </summary>
public record GeminiChatRequest : ChatBase
{
    /// <summary>
    /// 对话内容
    /// </summary>
    [JsonPropertyName("contents")]
    public List<GeminiChatContent> Contents { get; init; } = [];
}

/// <summary>
/// 一轮对话内容
/// </summary>
public record GeminiChatContent : ChatBase
{
    /// <summary>
    /// 角色：user / model
    /// </summary>
    [JsonPropertyName("role")]
    public string Role { get; init; } = "user";

    /// <summary>
    /// 内容片段
    /// </summary>
    [JsonPropertyName("parts")]
    public List<GeminiChatPart> Parts { get; init; } = [];
}

/// <summary>
/// 一个内容片段
/// </summary>
public record GeminiChatPart : ChatBase
{
    /// <summary>
    /// 文本
    /// </summary>
    [JsonPropertyName("text")]
    public string Text { get; init; } = string.Empty;
}

/// <summary>
/// Gemini 的响应
/// </summary>
public record GeminiChatResponse : ChatBase
{
    /// <summary>
    /// 候选结果
    /// </summary>
    [JsonPropertyName("candidates")]
    public List<GeminiChatCandidate> Candidates { get; init; } = [];

    /// <summary>
    /// 用量统计，每帧都发且是累计值
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("usageMetadata")]
    public GeminiChatUsage? UsageMetadata { get; init; }

    /// <summary>
    /// 模型版本
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("modelVersion")]
    public string? ModelVersion { get; init; }

    /// <summary>
    /// 流内错误
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("error")]
    public GeminiError? Error { get; init; }
}

/// <summary>
/// Gemini 的错误详情
/// </summary>
public record GeminiError
{
    /// <summary>
    /// 错误码
    /// </summary>
    [JsonPropertyName("code")]
    public int Code { get; init; }

    /// <summary>
    /// 面向调用方的说明
    /// </summary>
    [JsonPropertyName("message")]
    public string Message { get; init; } = string.Empty;

    /// <summary>
    /// 状态名，例如 <c>INTERNAL</c>
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("status")]
    public string? Status { get; init; }
}

/// <summary>
/// 一个候选结果
/// </summary>
public record GeminiChatCandidate : ChatBase
{
    /// <summary>
    /// 序号
    /// </summary>
    [JsonPropertyName("index")]
    public int Index { get; init; }

    /// <summary>
    /// 内容
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("content")]
    public GeminiChatContent? Content { get; init; }

    /// <summary>
    /// 结束原因：STOP / MAX_TOKENS / SAFETY / RECITATION
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("finishReason")]
    public string? FinishReason { get; init; }
}

/// <summary>
/// Gemini 的用量
/// </summary>
public record GeminiChatUsage : ChatBase
{
    /// <summary>
    /// 输入 token 数
    /// </summary>
    [JsonPropertyName("promptTokenCount")]
    public int PromptTokenCount { get; init; }

    /// <summary>
    /// 输出 token 数
    /// </summary>
    [JsonPropertyName("candidatesTokenCount")]
    public int CandidatesTokenCount { get; init; }

    /// <summary>
    /// 合计 token 数
    /// </summary>
    [JsonPropertyName("totalTokenCount")]
    public int TotalTokenCount { get; init; }
}
