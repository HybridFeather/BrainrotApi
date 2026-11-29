using SqlSugar;

namespace BrainrotApi.Core.Data.Entity.Gateway;

/// <summary>
///     Midjourney 任务表，存绘图任务的提示词、上游任务 id、结果地址与计费信息
/// </summary>
/// <remarks>
///     对应 new-api: model/midjourney.go 的 <c>Midjourney</c>。<c>TaskQueryParams</c> 只是查询条件
///     结构体，不落表，因此不生成实体。
/// </remarks>
[SugarTable("gateway_midjourneys")]
public class MidjourneyEntity
{
    /// <summary>
    ///     主键
    /// </summary>
    [SugarColumn(ColumnName = "id", IsPrimaryKey = true, IsIdentity = true)]
    public int Id { get; init; }

    /// <summary>
    ///     上游返回的状态码
    /// </summary>
    [SugarColumn(ColumnName = "code", IsNullable = false)]
    public int Code { get; init; }

    /// <summary>
    ///     发起任务的用户 id
    /// </summary>
    [SugarColumn(ColumnName = "user_id", IsNullable = false)]
    public int UserId { get; init; }

    /// <summary>
    ///     操作类型，如 imagine、upscale、blend、describe
    /// </summary>
    [SugarColumn(ColumnName = "action", Length = 40, IsNullable = false)]
    public string Action { get; init; } = string.Empty;

    /// <summary>
    ///     上游 Midjourney 任务 id，回查任务状态时使用
    /// </summary>
    [SugarColumn(ColumnName = "mj_id", IsNullable = false)]
    public string MjId { get; init; } = string.Empty;

    /// <summary>
    ///     用户提交的原始提示词
    /// </summary>
    [SugarColumn(ColumnName = "prompt", IsNullable = false)]
    public string Prompt { get; init; } = string.Empty;

    /// <summary>
    ///     实际发给上游的英文提示词
    /// </summary>
    [SugarColumn(ColumnName = "prompt_en", IsNullable = false)]
    public string PromptEn { get; init; } = string.Empty;

    /// <summary>
    ///     任务描述
    /// </summary>
    [SugarColumn(ColumnName = "description", IsNullable = false)]
    public string Description { get; init; } = string.Empty;

    /// <summary>
    ///     上游返回的任务状态原文
    /// </summary>
    [SugarColumn(ColumnName = "state", IsNullable = false)]
    public string State { get; init; } = string.Empty;

    /// <summary>
    ///     提交时间，Unix 秒
    /// </summary>
    [SugarColumn(ColumnName = "submit_time", IsNullable = false)]
    public long SubmitTime { get; init; }

    /// <summary>
    ///     开始执行时间，Unix 秒
    /// </summary>
    [SugarColumn(ColumnName = "start_time", IsNullable = false)]
    public long StartTime { get; init; }

    /// <summary>
    ///     完成时间，Unix 秒
    /// </summary>
    [SugarColumn(ColumnName = "finish_time", IsNullable = false)]
    public long FinishTime { get; init; }

    /// <summary>
    ///     结果图片地址
    /// </summary>
    [SugarColumn(ColumnName = "image_url", IsNullable = false)]
    public string ImageUrl { get; init; } = string.Empty;

    /// <summary>
    ///     结果视频地址
    /// </summary>
    [SugarColumn(ColumnName = "video_url", IsNullable = false)]
    public string VideoUrl { get; init; } = string.Empty;

    /// <summary>
    ///     多个结果视频地址
    /// </summary>
    [SugarColumn(ColumnName = "video_urls", IsNullable = false)]
    public string VideoUrls { get; init; } = string.Empty;

    /// <summary>
    ///     任务状态
    /// </summary>
    [SugarColumn(ColumnName = "status", Length = 20, IsNullable = false)]
    public string Status { get; init; } = string.Empty;

    /// <summary>
    ///     任务进度百分比文本，100% 表示已完成
    /// </summary>
    [SugarColumn(ColumnName = "progress", Length = 30, IsNullable = false)]
    public string Progress { get; init; } = string.Empty;

    /// <summary>
    ///     失败原因
    /// </summary>
    [SugarColumn(ColumnName = "fail_reason", IsNullable = false)]
    public string FailReason { get; init; } = string.Empty;

    /// <summary>
    ///     提交任务所用的渠道 id
    /// </summary>
    [SugarColumn(ColumnName = "channel_id", IsNullable = false)]
    public int ChannelId { get; init; }

    /// <summary>
    ///     该任务消耗的额度
    /// </summary>
    [SugarColumn(ColumnName = "quota", IsNullable = false)]
    public int Quota { get; init; }

    /// <summary>
    ///     结果上可继续操作的动作按钮，JSON 文本
    /// </summary>
    [SugarColumn(ColumnName = "buttons", IsNullable = false)]
    public string Buttons { get; init; } = string.Empty;

    /// <summary>
    ///     任务扩展属性，JSON 文本
    /// </summary>
    [SugarColumn(ColumnName = "properties", IsNullable = false)]
    public string Properties { get; init; } = string.Empty;

    /// <summary>
    ///     结算该任务所用的令牌 id
    /// </summary>
    [SugarColumn(ColumnName = "token_id", IsNullable = false)]
    public int TokenId { get; init; }

    /// <summary>
    ///     实际计费的渠道 id；非零时优先于提交渠道
    /// </summary>
    [SugarColumn(ColumnName = "billing_channel_id", IsNullable = false)]
    public int BillingChannelId { get; init; }
}
