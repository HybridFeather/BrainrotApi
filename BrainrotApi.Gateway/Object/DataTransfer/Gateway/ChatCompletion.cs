using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace BrainrotApi.Gateway.Object.DataTransfer.Gateway;

/// <summary>
///     Chat Completions 请求，遵循 OpenAI 原始格式
/// </summary>
/// <remarks>
///     对应 new-api: relaykit/dto 的 <c>GeneralOpenAIRequest</c>，以及 relay/relay_adaptor.go 的分发入口。
///     <para>
///         这里的属性**刻意使用可空类型**：<c>/v1</c> 面要与上游的"字段缺失"语义保持一致，
///         缺省与显式传 <c>0</c> 必须能区分开，所以不能套用实体层「一律非空」的约定。
///         可空属性统一标注 <see cref="JsonIgnoreCondition.WhenWritingNull" />，序列化时缺失的字段不出现在 JSON 里。
///     </para>
///     <para>
///         new-api 的 <c>GeneralOpenAIRequest</c> 有数十个字段（tools、response_format、logprobs 等），
///         这里只保留第一条链路要用的部分，其余等接入时再补。
///     </para>
/// </remarks>
public class ChatCompletionRequest
{
    /// <summary>
    ///     模型名，可能带分组或渠道前缀，需要经过模型映射后才会落到上游
    /// </summary>
    [JsonPropertyName("model")]
    public string Model { get; init; } = string.Empty;

    /// <summary>
    ///     对话消息列表
    /// </summary>
    [JsonPropertyName("messages")]
    public List<ChatMessage> Messages { get; init; } = [];

    /// <summary>
    ///     是否流式返回；为 true 时响应变成 SSE，不是 JSON
    /// </summary>
    [JsonPropertyName("stream")]
    public bool Stream { get; init; }

    /// <summary>
    ///     生成的最大 token 数，缺省表示用上游默认值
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
    ///     生成条数，缺省为 1
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("n")]
    public int? N { get; init; }

    /// <summary>
    ///     停止词，可能是单个字符串也可能是数组，形状不定
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("stop")]
    public JsonNode? Stop { get; init; }

    /// <summary>
    ///     终端用户标识，透传给上游用于滥用追踪
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("user")]
    public string? User { get; init; }
}

/// <summary>
///     一条对话消息
/// </summary>
public class ChatMessage
{
    /// <summary>
    ///     角色：system / user / assistant / tool
    /// </summary>
    [JsonPropertyName("role")]
    public string Role { get; init; } = string.Empty;

    /// <summary>
    ///     消息内容，可能是纯字符串，也可能是多模态片段数组，形状不定
    /// </summary>
    /// <remarks>
    ///     对应 new-api 里 <c>Content any</c> 那一类字段。上游允许 string 或 array 两种形状，
    ///     用 <see cref="JsonNode" /> 原样承接，不为它造联合类型。
    /// </remarks>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("content")]
    public JsonNode? Content { get; init; }
}

/// <summary>
///     Chat Completions 响应，遵循 OpenAI 原始格式
/// </summary>
/// <remarks>
///     对应 new-api: relaykit/dto 的 <c>OpenAITextResponse</c>。
///     <c>/v1</c> 面**不套** <c>BaseResponse</c> 外壳，成功与错误都按上游形状原样返回。
/// </remarks>
public class ChatCompletionResponse
{
    /// <summary>
    ///     响应标识，形如 <c>chatcmpl-...</c>
    /// </summary>
    [JsonPropertyName("id")]
    public string Id { get; init; } = string.Empty;

    /// <summary>
    ///     对象类型，固定为 <c>chat.completion</c>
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
    public List<ChatCompletionChoice> Choices { get; init; } = [];

    /// <summary>
    ///     用量统计
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("usage")]
    public ChatCompletionUsage? Usage { get; init; }
}

/// <summary>
///     一个候选结果
/// </summary>
public class ChatCompletionChoice
{
    /// <summary>
    ///     序号，从 0 开始
    /// </summary>
    [JsonPropertyName("index")]
    public int Index { get; init; }

    /// <summary>
    ///     模型产出的消息
    /// </summary>
    [JsonPropertyName("message")]
    public ChatMessage Message { get; init; } = new();

    /// <summary>
    ///     结束原因：stop / length / tool_calls 等
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("finish_reason")]
    public string? FinishReason { get; init; }
}

/// <summary>
///     用量统计
/// </summary>
/// <remarks>
///     计费完全依赖这三个值，不要在这里做任何"估算"或"取整"。
/// </remarks>
public class ChatCompletionUsage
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
