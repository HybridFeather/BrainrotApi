using System.Text.Json.Serialization;

namespace BrainrotApi.Core.Object.DataTransfer.Chat;

/// <summary>
/// Claude Messages 流式响应里的一个事件
/// </summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "type")]
[JsonDerivedType(typeof(ClaudeMessageStartEvent), "message_start")]
[JsonDerivedType(typeof(ClaudeContentBlockStartEvent), "content_block_start")]
[JsonDerivedType(typeof(ClaudeContentBlockDeltaEvent), "content_block_delta")]
[JsonDerivedType(typeof(ClaudeContentBlockStopEvent), "content_block_stop")]
[JsonDerivedType(typeof(ClaudeMessageDeltaEvent), "message_delta")]
[JsonDerivedType(typeof(ClaudeMessageStopEvent), "message_stop")]
[JsonDerivedType(typeof(ClaudePingEvent), "ping")]
[JsonDerivedType(typeof(ClaudeStreamErrorEvent), "error")]
public abstract record ClaudeStreamEvent;

/// <summary>
/// 开场事件：整个响应嵌在 <c>message</c> 里
/// </summary>
public record ClaudeMessageStartEvent : ClaudeStreamEvent
{
    /// <summary>
    /// 完整响应，结构与 <c>POST /v1/messages</c> 的非流式响应一致
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("message")]
    public ClaudeChatResponse? Message { get; init; }
}

/// <summary>
/// 内容块开始
/// </summary>
public record ClaudeContentBlockStartEvent : ClaudeStreamEvent
{
    /// <summary>
    /// 内容块序号，从 0 开始
    /// </summary>
    [JsonPropertyName("index")]
    public int Index { get; init; }

    /// <summary>
    /// 内容块的开头部分
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("content_block")]
    public ClaudeContentBlock? ContentBlock { get; init; }
}

/// <summary>
/// 正文增量：真正带内容的那个事件
/// </summary>
public record ClaudeContentBlockDeltaEvent : ClaudeStreamEvent
{
    /// <summary>
    /// 内容块序号，与 <see cref="ClaudeContentBlockStartEvent" /> 的对应
    /// </summary>
    [JsonPropertyName("index")]
    public int Index { get; init; }

    /// <summary>
    /// 增量载荷，具体是哪一种看 <see cref="ClaudeContentBlockDelta.Type" />
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("delta")]
    public ClaudeContentBlockDelta? Delta { get; init; }
}

/// <summary>
/// 内容块结束
/// </summary>
public record ClaudeContentBlockStopEvent : ClaudeStreamEvent
{
    /// <summary>
    /// 内容块序号
    /// </summary>
    [JsonPropertyName("index")]
    public int Index { get; init; }
}

/// <summary>
/// 收尾事件：结束原因与输出侧用量
/// </summary>
public record ClaudeMessageDeltaEvent : ClaudeStreamEvent
{
    /// <summary>
    /// 结束信息
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("delta")]
    public ClaudeMessageDelta? Delta { get; init; }

    /// <summary>
    /// 输出侧用量
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("usage")]
    public ClaudeChatUsage? Usage { get; init; }
}

/// <summary>
/// 流结束，没有载荷
/// </summary>
public record ClaudeMessageStopEvent : ClaudeStreamEvent;

/// <summary>
/// 心跳，必须能安静忽略
/// </summary>
public record ClaudePingEvent : ClaudeStreamEvent;

/// <summary>
/// 流内错误
/// </summary>
public record ClaudeStreamErrorEvent : ClaudeStreamEvent
{
    /// <summary>
    /// 错误详情
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("error")]
    public ClaudeStreamError? Error { get; init; }
}

/// <summary>
/// 一个内容块的开头
/// </summary>
public record ClaudeContentBlock
{
    /// <summary>
    /// 块类型，文本块为 <c>text</c>
    /// </summary>
    [JsonPropertyName("type")]
    public string Type { get; init; } = string.Empty;

    /// <summary>
    /// 文本，非文本块为空
    /// </summary>
    [JsonPropertyName("text")]
    public string Text { get; init; } = string.Empty;
}

/// <summary>
/// 正文增量的载荷
/// </summary>
public record ClaudeContentBlockDelta
{
    /// <summary>
    /// 增量类型，决定下面哪个字段有值
    /// </summary>
    [JsonPropertyName("type")]
    public string Type { get; init; } = string.Empty;

    /// <summary>
    /// 文本增量
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("text")]
    public string? Text { get; init; }

    /// <summary>
    /// 工具调用参数的 JSON 分片，需要按顺序拼接
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("partial_json")]
    public string? PartialJson { get; init; }

    /// <summary>
    /// 推理内容增量
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("thinking")]
    public string? Thinking { get; init; }
}

/// <summary>
/// <c>message_delta</c> 事件里的结束信息
/// </summary>
public record ClaudeMessageDelta
{
    /// <summary>
    /// 结束原因：end_turn / max_tokens / stop_sequence / tool_use / refusal
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("stop_reason")]
    public string? StopReason { get; init; }

    /// <summary>
    /// 命中的停止序列
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("stop_sequence")]
    public string? StopSequence { get; init; }
}

/// <summary>
/// 流内错误详情
/// </summary>
public record ClaudeStreamError
{
    /// <summary>
    /// 错误类型，例如 <c>overloaded_error</c>
    /// </summary>
    [JsonPropertyName("type")]
    public string Type { get; init; } = string.Empty;

    /// <summary>
    /// 面向调用方的说明
    /// </summary>
    [JsonPropertyName("message")]
    public string Message { get; init; } = string.Empty;
}
