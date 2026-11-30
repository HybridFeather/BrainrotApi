using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace BrainrotApi.Core.Object.DataTransfer.Chat;

/// <summary>
///     OpenAI 老接口 <c>POST /v1/chat/completions</c> 的请求
/// </summary>
/// <remarks>
///     对应 new-api: relaykit/dto 的 <c>GeneralOpenAIRequest</c>。
///     可空属性刻意用可空类型：<c>/v1</c> 面要区分「字段缺失」和「显式传 0」。
/// </remarks>
public record ChatGptRequest : ChatBase
{
    /// <summary>
    ///     模型名
    /// </summary>
    [JsonPropertyName("model")]
    public string Model { get; init; } = string.Empty;

    /// <summary>
    ///     对话消息列表
    /// </summary>
    [JsonPropertyName("messages")]
    public List<ChatGptMessage> Messages { get; init; } = [];

    /// <summary>
    ///     是否流式返回
    /// </summary>
    [JsonPropertyName("stream")]
    public bool Stream { get; init; }

    /// <summary>
    ///     流式统计开关；网关会替客户端补上 <c>include_usage</c>，否则上游不给用量
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("stream_options")]
    public ChatGptStreamOptions? StreamOptions { get; init; }

    /// <summary>
    ///     生成的最大 token 数
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("max_tokens")]
    public int? MaxTokens { get; init; }

    /// <summary>
    ///     采样温度
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("temperature")]
    public double? Temperature { get; init; }

    /// <summary>
    ///     核采样阈值
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("top_p")]
    public double? TopP { get; init; }

    /// <summary>
    ///     停止词，可能是字符串也可能是数组
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("stop")]
    public JsonNode? Stop { get; init; }

    /// <summary>
    ///     终端用户标识
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("user")]
    public string? User { get; init; }
}

/// <summary>
///     流式统计开关
/// </summary>
public record ChatGptStreamOptions : ChatBase
{
    /// <summary>
    ///     是否在流末尾补一帧用量统计
    /// </summary>
    [JsonPropertyName("include_usage")]
    public bool IncludeUsage { get; init; }
}

/// <summary>
///     一条对话消息
/// </summary>
public record ChatGptMessage : ChatBase
{
    /// <summary>
    ///     角色：system / user / assistant / tool
    /// </summary>
    [JsonPropertyName("role")]
    public string Role { get; init; } = string.Empty;

    /// <summary>
    ///     消息内容，可能是字符串，也可能是多模态片段数组
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("content")]
    public JsonNode? Content { get; init; }
}

/// <summary>
///     OpenAI 老接口的响应
/// </summary>
public record ChatGptResponse : ChatBase
{
    /// <summary>
    ///     响应标识
    /// </summary>
    [JsonPropertyName("id")]
    public string Id { get; init; } = string.Empty;

    /// <summary>
    ///     对象类型，非流式为 <c>chat.completion</c>，流式为 <c>chat.completion.chunk</c>
    /// </summary>
    [JsonPropertyName("object")]
    public string Object { get; init; } = "chat.completion";

    /// <summary>
    ///     创建时间，Unix 秒
    /// </summary>
    [JsonPropertyName("created")]
    public long Created { get; init; }

    /// <summary>
    ///     实际服务的模型名
    /// </summary>
    [JsonPropertyName("model")]
    public string Model { get; init; } = string.Empty;

    /// <summary>
    ///     候选结果列表
    /// </summary>
    [JsonPropertyName("choices")]
    public List<ChatGptChoice> Choices { get; init; } = [];

    /// <summary>
    ///     用量统计
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("usage")]
    public ChatGptUsage? Usage { get; init; }
}

/// <summary>
///     一个候选结果
/// </summary>
public record ChatGptChoice : ChatBase
{
    /// <summary>
    ///     序号，从 0 开始
    /// </summary>
    [JsonPropertyName("index")]
    public int Index { get; init; }

    /// <summary>
    ///     非流式下的完整消息；流式下为空
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("message")]
    public ChatGptMessage? Message { get; init; }

    /// <summary>
    ///     流式下的增量；非流式下为空
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("delta")]
    public ChatGptMessage? Delta { get; init; }

    /// <summary>
    ///     结束原因：stop / length / tool_calls / content_filter
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("finish_reason")]
    public string? FinishReason { get; init; }
}

/// <summary>
///     用量统计
/// </summary>
public record ChatGptUsage : ChatBase
{
    /// <summary>
    ///     输入 token 数
    /// </summary>
    [JsonPropertyName("prompt_tokens")]
    public int PromptTokens { get; init; }

    /// <summary>
    ///     输出 token 数
    /// </summary>
    [JsonPropertyName("completion_tokens")]
    public int CompletionTokens { get; init; }

    /// <summary>
    ///     合计 token 数
    /// </summary>
    [JsonPropertyName("total_tokens")]
    public int TotalTokens { get; init; }
}

/// <summary>
///     OpenAI 新接口 <c>POST /v1/responses</c> 的请求
/// </summary>
/// <remarks>
///     与老接口的根本差别：输入叫 <c>input</c>（字符串或消息数组），输出叫 <c>output</c>（多层嵌套）。
///     为了与老结构区分开，这一组统一带 <c>New</c> 后缀。
/// </remarks>
public record ChatGptNewRequest : ChatBase
{
    /// <summary>
    ///     模型名
    /// </summary>
    [JsonPropertyName("model")]
    public string Model { get; init; } = string.Empty;

    /// <summary>
    ///     输入文本或消息数组
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("input")]
    public JsonNode? Input { get; init; }

    /// <summary>
    ///     是否流式返回
    /// </summary>
    [JsonPropertyName("stream")]
    public bool Stream { get; init; }

    /// <summary>
    ///     生成的最大 token 数
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("max_output_tokens")]
    public int? MaxOutputTokens { get; init; }
}

/// <summary>
///     OpenAI 新接口的响应
/// </summary>
public record ChatGptNewResponse : ChatBase
{
    /// <summary>
    ///     响应标识
    /// </summary>
    [JsonPropertyName("id")]
    public string Id { get; init; } = string.Empty;

    /// <summary>
    ///     对象类型，固定为 <c>response</c>
    /// </summary>
    [JsonPropertyName("object")]
    public string Object { get; init; } = "response";

    /// <summary>
    ///     创建时间，Unix 秒
    /// </summary>
    [JsonPropertyName("created_at")]
    public long CreatedAt { get; init; }

    /// <summary>
    ///     模型名
    /// </summary>
    [JsonPropertyName("model")]
    public string Model { get; init; } = string.Empty;

    /// <summary>
    ///     状态：in_progress / completed / failed
    /// </summary>
    [JsonPropertyName("status")]
    public string Status { get; init; } = "completed";

    /// <summary>
    ///     输出项列表
    /// </summary>
    [JsonPropertyName("output")]
    public List<ChatGptNewOutput> Output { get; init; } = [];

    /// <summary>
    ///     用量统计
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("usage")]
    public ChatGptNewUsage? Usage { get; init; }
}

/// <summary>
///     一个输出项
/// </summary>
public record ChatGptNewOutput : ChatBase
{
    /// <summary>
    ///     输出项标识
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
    ///     内容块列表
    /// </summary>
    [JsonPropertyName("content")]
    public List<ChatGptNewContent> Content { get; init; } = [];
}

/// <summary>
///     一个内容块
/// </summary>
public record ChatGptNewContent : ChatBase
{
    /// <summary>
    ///     类型，固定为 <c>output_text</c>
    /// </summary>
    [JsonPropertyName("type")]
    public string Type { get; init; } = "output_text";

    /// <summary>
    ///     文本
    /// </summary>
    [JsonPropertyName("text")]
    public string Text { get; init; } = string.Empty;
}

/// <summary>
///     OpenAI 新接口的用量
/// </summary>
/// <remarks>
///     字段名与老接口不同：<c>input_tokens</c> / <c>output_tokens</c>。
/// </remarks>
public record ChatGptNewUsage : ChatBase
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

    /// <summary>
    ///     合计 token 数
    /// </summary>
    [JsonPropertyName("total_tokens")]
    public int TotalTokens { get; init; }
}
