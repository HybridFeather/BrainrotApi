using System.Text.Json.Serialization;

namespace BrainrotApi.Core.Object.DataTransfer.Chat;

/// <summary>
///     Claude Messages 流式响应里的一个事件
/// </summary>
/// <remarks>
///     对应 new-api: relaykit/dto 的 <c>ClaudeResponse</c>（Go 那边是一个「全是可空字段」的大结构）。
///     上游每条 SSE 的 <c>data:</c> 都是一个事件，<c>type</c> 字段决定它的结构。
///     这里用 System.Text.Json 的多态反序列化按 <c>type</c> 分派到具体类型，
///     而不是在业务代码里 <c>switch</c> 字符串再手工取字段。
///     <para>
///         认不出来的事件类型反序列化会抛 <c>JsonException</c>，调用方应当跳过它：
///         流式协议里已经无法对一个不认识的事件做任何处理，为它中止整条流只会让故障面更大。
///     </para>
/// </remarks>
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
///     开场事件：整个响应嵌在 <c>message</c> 里
/// </summary>
/// <remarks>
///     输入侧用量（<c>input_tokens</c>）只在这一次出现，后面拿不到。
///     这也是唯一一个载荷与非流式响应完全同形的事件，所以直接复用 <see cref="ClaudeChatResponse" />。
/// </remarks>
public record ClaudeMessageStartEvent : ClaudeStreamEvent
{
    /// <summary>
    ///     完整响应，结构与 <c>POST /v1/messages</c> 的非流式响应一致
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("message")]
    public ClaudeChatResponse? Message { get; init; }
}

/// <summary>
///     内容块开始
/// </summary>
/// <remarks>
///     纯文本场景下这个事件没有有效载荷，可以忽略；块序号在 <c>index</c> 里。
/// </remarks>
public record ClaudeContentBlockStartEvent : ClaudeStreamEvent
{
    /// <summary>
    ///     内容块序号，从 0 开始
    /// </summary>
    [JsonPropertyName("index")]
    public int Index { get; init; }

    /// <summary>
    ///     内容块的开头部分
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("content_block")]
    public ClaudeContentBlock? ContentBlock { get; init; }
}

/// <summary>
///     正文增量：真正带内容的那个事件
/// </summary>
public record ClaudeContentBlockDeltaEvent : ClaudeStreamEvent
{
    /// <summary>
    ///     内容块序号，与 <see cref="ClaudeContentBlockStartEvent" /> 的对应
    /// </summary>
    [JsonPropertyName("index")]
    public int Index { get; init; }

    /// <summary>
    ///     增量载荷，具体是哪一种看 <see cref="ClaudeContentBlockDelta.Type" />
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("delta")]
    public ClaudeContentBlockDelta? Delta { get; init; }
}

/// <summary>
///     内容块结束
/// </summary>
public record ClaudeContentBlockStopEvent : ClaudeStreamEvent
{
    /// <summary>
    ///     内容块序号
    /// </summary>
    [JsonPropertyName("index")]
    public int Index { get; init; }
}

/// <summary>
///     收尾事件：结束原因与输出侧用量
/// </summary>
/// <remarks>
///     输出侧用量（<c>output_tokens</c>）只在这里出现，输入侧不会重复。
///     两半要跨事件拼起来才是完整用量，这是 Claude 与 OpenAI 最主要的协议差异。
/// </remarks>
public record ClaudeMessageDeltaEvent : ClaudeStreamEvent
{
    /// <summary>
    ///     结束信息
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("delta")]
    public ClaudeMessageDelta? Delta { get; init; }

    /// <summary>
    ///     输出侧用量
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("usage")]
    public ClaudeChatUsage? Usage { get; init; }
}

/// <summary>
///     流结束，没有载荷
/// </summary>
/// <remarks>
///     Claude 没有 OpenAI 的 <c>[DONE]</c> 哨兵，靠这个事件表示正常收尾。
/// </remarks>
public record ClaudeMessageStopEvent : ClaudeStreamEvent;

/// <summary>
///     心跳，必须能安静忽略
/// </summary>
public record ClaudePingEvent : ClaudeStreamEvent;

/// <summary>
///     流内错误
/// </summary>
/// <remarks>
///     形状与 OpenAI 的 <c>{"error":{...}}</c> 不同：Claude 把它包在具名事件里，
///     正文在 <c>error.message</c>。这是流已经建立之后才发生的失败，状态码改不了。
/// </remarks>
public record ClaudeStreamErrorEvent : ClaudeStreamEvent
{
    /// <summary>
    ///     错误详情
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("error")]
    public ClaudeStreamError? Error { get; init; }
}

/// <summary>
///     一个内容块的开头
/// </summary>
/// <remarks>
///     <b>已知简化</b>：只建模文本块。<c>tool_use</c> 块的 <c>id</c> / <c>name</c> / <c>input</c>
///     没有映射——工具调用尚未实现，与其留一半不如显式不认。
/// </remarks>
public record ClaudeContentBlock
{
    /// <summary>
    ///     块类型，文本块为 <c>text</c>
    /// </summary>
    [JsonPropertyName("type")]
    public string Type { get; init; } = string.Empty;

    /// <summary>
    ///     文本，非文本块为空
    /// </summary>
    [JsonPropertyName("text")]
    public string Text { get; init; } = string.Empty;
}

/// <summary>
///     正文增量的载荷
/// </summary>
/// <remarks>
///     刻意**不做**多态：<c>type</c> 单独留着，调用方自己判。
///     原因是把 <c>text_delta</c> / <c>input_json_delta</c> / <c>thinking_delta</c> 做成派生类型后，
///     上游新增一种 <c>type</c> 会让整个事件反序列化失败并被静默跳过——
///     那正是「工具调用悄悄失效」这类故障的来源。留一个显式的 <see cref="Type" />，
///     未知取值能被看见，也能被显式拒绝。
///     <para>
///         取值：<c>text_delta</c>（<see cref="Text" />）、
///         <c>input_json_delta</c>（<see cref="PartialJson" />）、
///         <c>thinking_delta</c>（<see cref="Thinking" />）。
///     </para>
/// </remarks>
public record ClaudeContentBlockDelta
{
    /// <summary>
    ///     增量类型，决定下面哪个字段有值
    /// </summary>
    [JsonPropertyName("type")]
    public string Type { get; init; } = string.Empty;

    /// <summary>
    ///     文本增量
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("text")]
    public string? Text { get; init; }

    /// <summary>
    ///     工具调用参数的 JSON 分片，需要按顺序拼接
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("partial_json")]
    public string? PartialJson { get; init; }

    /// <summary>
    ///     推理内容增量
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("thinking")]
    public string? Thinking { get; init; }
}

/// <summary>
///     <c>message_delta</c> 事件里的结束信息
/// </summary>
/// <remarks>
///     注意它与 <see cref="ClaudeContentBlockDelta" /> 是两个不同的类型：
///     这里的 <c>delta</c> 没有 <c>type</c> 字段，只有 <c>stop_reason</c>。
///     共用一个类型会让两边都变成可空字段的拼盘。
/// </remarks>
public record ClaudeMessageDelta
{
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
}

/// <summary>
///     流内错误详情
/// </summary>
public record ClaudeStreamError
{
    /// <summary>
    ///     错误类型，例如 <c>overloaded_error</c>
    /// </summary>
    [JsonPropertyName("type")]
    public string Type { get; init; } = string.Empty;

    /// <summary>
    ///     面向调用方的说明
    /// </summary>
    [JsonPropertyName("message")]
    public string Message { get; init; } = string.Empty;
}
