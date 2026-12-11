using System.Text.Json.Serialization;

namespace BrainrotApi.Console.Object.View.Log;

/// <summary>
/// 一条使用记录，只带表格展示的字段
/// </summary>
public record UsageLog
{
    /// <summary>
    /// 日志主键
    /// </summary>
    [JsonPropertyName("id")]
    public int Id { get; init; }

    /// <summary>
    /// 发生时间，Unix 秒
    /// </summary>
    [JsonPropertyName("created_at")]
    public long CreatedAt { get; init; }

    /// <summary>
    /// 令牌名称
    /// </summary>
    [JsonPropertyName("token_name")]
    public string TokenName { get; init; } = string.Empty;

    /// <summary>
    /// 模型名称
    /// </summary>
    [JsonPropertyName("model_name")]
    public string ModelName { get; init; } = string.Empty;

    /// <summary>
    /// 分组名称
    /// </summary>
    [JsonPropertyName("group")]
    public string Group { get; init; } = string.Empty;

    /// <summary>
    /// 输入 token
    /// </summary>
    [JsonPropertyName("prompt_tokens")]
    public int PromptTokens { get; init; }

    /// <summary>
    /// 输出 token
    /// </summary>
    [JsonPropertyName("completion_tokens")]
    public int CompletionTokens { get; init; }

    /// <summary>
    /// 消费额度
    /// </summary>
    [JsonPropertyName("quota")]
    public long Quota { get; init; }

    /// <summary>
    /// 耗时，单位秒
    /// </summary>
    [JsonPropertyName("use_time")]
    public int UseTime { get; init; }

    /// <summary>
    /// 是否为流式调用
    /// </summary>
    [JsonPropertyName("is_stream")]
    public bool IsStream { get; init; }
}
