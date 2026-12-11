using System.Text.Json.Serialization;

namespace BrainrotApi.Console.Object.View.User;

/// <summary>
/// 概览顶部的指标卡数据
/// </summary>
public record OverviewSummary
{
    /// <summary>
    /// 剩余额度
    /// </summary>
    [JsonPropertyName("balance_quota")]
    public long BalanceQuota { get; init; }

    /// <summary>
    /// 今日消费额度
    /// </summary>
    [JsonPropertyName("today_quota")]
    public long TodayQuota { get; init; }

    /// <summary>
    /// 今日请求数
    /// </summary>
    [JsonPropertyName("today_requests")]
    public int TodayRequests { get; init; }

    /// <summary>
    /// 今日消耗 token 数
    /// </summary>
    [JsonPropertyName("today_tokens")]
    public long TodayTokens { get; init; }

    /// <summary>
    /// 累计消费额度
    /// </summary>
    [JsonPropertyName("total_quota")]
    public long TotalQuota { get; init; }

    /// <summary>
    /// 累计消耗 token 数
    /// </summary>
    [JsonPropertyName("total_tokens")]
    public long TotalTokens { get; init; }

    /// <summary>
    /// 今日成功请求数
    /// </summary>
    [JsonPropertyName("today_success_requests")]
    public int TodaySuccessRequests { get; init; }

    /// <summary>
    /// 今日失败请求数
    /// </summary>
    [JsonPropertyName("today_failed_requests")]
    public int TodayFailedRequests { get; init; }

    /// <summary>
    /// 今日平均耗时，单位秒
    /// </summary>
    [JsonPropertyName("today_avg_seconds")]
    public double TodayAvgSeconds { get; init; }
}

/// <summary>
/// 趋势图的一个数据点
/// </summary>
public record TrendPoint
{
    /// <summary>
    /// 日期，形如 2026-12-07
    /// </summary>
    [JsonPropertyName("date")]
    public string Date { get; init; } = string.Empty;

    /// <summary>
    /// 当日请求数
    /// </summary>
    [JsonPropertyName("requests")]
    public int Requests { get; init; }

    /// <summary>
    /// 当日消耗 token
    /// </summary>
    [JsonPropertyName("tokens")]
    public long Tokens { get; init; }

    /// <summary>
    /// 当日消费额度
    /// </summary>
    [JsonPropertyName("quota")]
    public long Quota { get; init; }
}

/// <summary>
/// 单个模型的用量汇总
/// </summary>
public record ModelUsageItem
{
    /// <summary>
    /// 模型名称
    /// </summary>
    [JsonPropertyName("model_name")]
    public string ModelName { get; init; } = string.Empty;

    /// <summary>
    /// 消费额度
    /// </summary>
    [JsonPropertyName("quota")]
    public long Quota { get; init; }

    /// <summary>
    /// 消耗 token
    /// </summary>
    [JsonPropertyName("tokens")]
    public long Tokens { get; init; }

    /// <summary>
    /// 请求数
    /// </summary>
    [JsonPropertyName("requests")]
    public int Requests { get; init; }
}

/// <summary>
/// 最近请求里的一条记录
/// </summary>
public record RecentRequestItem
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
    /// 模型名称
    /// </summary>
    [JsonPropertyName("model_name")]
    public string ModelName { get; init; } = string.Empty;

    /// <summary>
    /// 使用的令牌名称
    /// </summary>
    [JsonPropertyName("token_name")]
    public string TokenName { get; init; } = string.Empty;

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

    /// <summary>
    /// 是否成功
    /// </summary>
    [JsonPropertyName("success")]
    public bool Success { get; init; }
}
