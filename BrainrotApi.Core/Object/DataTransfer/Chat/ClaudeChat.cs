using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace BrainrotApi.Core.Object.DataTransfer.Chat;

/// <summary>
///     Claude Messages 接口 <c>POST /v1/messages</c> 的请求
/// </summary>
/// <remarks>
///     对应 new-api: relaykit/dto 的 <c>ClaudeRequest</c>。
///     <c>max_tokens</c> 是必填项，客户端没给时由网关兜底。
/// </remarks>
public record ClaudeChatRequest : ChatBase
{
    /// <summary>
    ///     模型名
    /// </summary>
    [JsonPropertyName("model")]
    public string Model { get; init; } = string.Empty;

    /// <summary>
    ///     生成的最大 token 数
    /// </summary>
    [JsonPropertyName("max_tokens")]
    public int MaxTokens { get; init; }

    /// <summary>
    ///     对话消息列表
    /// </summary>
    [JsonPropertyName("messages")]
    public List<ClaudeChatMessage> Messages { get; init; } = [];

    /// <summary>
    ///     是否流式返回
    /// </summary>
    [JsonPropertyName("stream")]
    public bool Stream { get; init; }
}

/// <summary>
///     一条 Claude 消息
/// </summary>
public record ClaudeChatMessage : ChatBase
{
    /// <summary>
    ///     角色：user / assistant
    /// </summary>
    [JsonPropertyName("role")]
    public string Role { get; init; } = string.Empty;

    /// <summary>
    ///     内容，可能是字符串，也可能是内容块数组
    /// </summary>
    [JsonPropertyName("content")]
    public JsonNode? Content { get; init; }
}

/// <summary>
///     Claude Messages 接口的响应
/// </summary>
public record ClaudeChatResponse : ChatBase
{
    /// <summary>
    ///     消息标识
    /// </summary>
    [JsonPropertyName("id")]
    public string Id { get; init; } = string.Empty;

    /// <summary>
    ///     类型，固定为 <c>message</c>
    /// </summary>
    [JsonPropertyName("type")]
    public string Type { get; init; } = "message";

    /// <summary>
    ///     角色
    /// </summary>
    [JsonPropertyName("role")]
    public string Role { get; init; } = "assistant";

    /// <summary>
    ///     模型名
    /// </summary>
    [JsonPropertyName("model")]
    public string Model { get; init; } = string.Empty;

    /// <summary>
    ///     内容块列表
    /// </summary>
    [JsonPropertyName("content")]
    public List<ClaudeChatContent> Content { get; init; } = [];

    /// <summary>
    ///     结束原因：end_turn / max_tokens / stop_sequence / tool_use / refusal
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("stop_reason")]
    public string? StopReason { get; init; }

    /// <summary>
    ///     命中的停止序列
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("stop_sequence")]
    public string? StopSequence { get; init; }

    /// <summary>
    ///     用量统计
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("usage")]
    public ClaudeChatUsage? Usage { get; init; }
}

/// <summary>
///     一个内容块
/// </summary>
public record ClaudeChatContent : ChatBase
{
    /// <summary>
    ///     类型，文本块为 <c>text</c>
    /// </summary>
    [JsonPropertyName("type")]
    public string Type { get; init; } = "text";

    /// <summary>
    ///     文本
    /// </summary>
    [JsonPropertyName("text")]
    public string Text { get; init; } = string.Empty;
}

/// <summary>
///     Claude 的用量
/// </summary>
/// <remarks>
///     流式下被拆成两半：输入侧在 <c>message_start</c>，输出侧在 <c>message_delta</c>。
/// </remarks>
public record ClaudeChatUsage : ChatBase
{
    /// <summary>
    ///     输入 token 数
    /// </summary>
    [JsonPropertyName("input_tokens")]
    public int InputTokens { get; init; }

    /// <summary>
    ///     输出 token 数
    /// </summary>
    [JsonPropertyName("output_tokens")]
    public int OutputTokens { get; init; }
}
