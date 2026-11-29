using SqlSugar;

namespace BrainrotApi.Core.Data.Entity.Gateway;

/// <summary>
///     请求日志表，逐条记录充值、消费、管理、报错与退款事件，是本系统对账与排障的主数据来源
/// </summary>
/// <remarks>
///     对应 new-api: model/log.go 的 <c>Log</c>。
/// </remarks>
[SugarTable("logs")]
public class LogEntity
{
    /// <summary>
    ///     主键
    /// </summary>
    [SugarColumn(ColumnName = "id", IsPrimaryKey = true, IsIdentity = true)]
    public int Id { get; init; }

    /// <summary>
    ///     日志归属的用户 id
    /// </summary>
    [SugarColumn(ColumnName = "user_id", IsNullable = false)]
    public int UserId { get; init; }

    /// <summary>
    ///     记录创建时间，Unix 秒
    /// </summary>
    [SugarColumn(ColumnName = "created_at", IsNullable = false)]
    public long CreatedAt { get; init; }

    /// <summary>
    ///     日志类型：1 充值、2 消费、3 管理、4 系统、5 报错、6 退款、7 登录
    /// </summary>
    [SugarColumn(ColumnName = "type", IsNullable = false)]
    public int Type { get; init; }

    /// <summary>
    ///     日志正文，消费与报错日志里是消息数组序列化后的 JSON 文本
    /// </summary>
    [SugarColumn(ColumnName = "content", IsNullable = false)]
    public string Content { get; init; } = string.Empty;

    /// <summary>
    ///     写入时的用户名快照，避免列表查询回表关联用户
    /// </summary>
    [SugarColumn(ColumnName = "username", IsNullable = false)]
    public string Username { get; init; } = string.Empty;

    /// <summary>
    ///     调用所用令牌的名称
    /// </summary>
    [SugarColumn(ColumnName = "token_name", IsNullable = false)]
    public string TokenName { get; init; } = string.Empty;

    /// <summary>
    ///     本次调用命中的模型名称
    /// </summary>
    [SugarColumn(ColumnName = "model_name", IsNullable = false)]
    public string ModelName { get; init; } = string.Empty;

    /// <summary>
    ///     本次事件涉及的原生额度，消费为扣减额、充值为增加额
    /// </summary>
    [SugarColumn(ColumnName = "quota", IsNullable = false)]
    public int Quota { get; init; }

    /// <summary>
    ///     上游计量出的输入 token 数
    /// </summary>
    [SugarColumn(ColumnName = "prompt_tokens", IsNullable = false)]
    public int PromptTokens { get; init; }

    /// <summary>
    ///     上游计量出的输出 token 数
    /// </summary>
    [SugarColumn(ColumnName = "completion_tokens", IsNullable = false)]
    public int CompletionTokens { get; init; }

    /// <summary>
    ///     一次调用的总耗时，单位秒
    /// </summary>
    [SugarColumn(ColumnName = "use_time", IsNullable = false)]
    public int UseTime { get; init; }

    /// <summary>
    ///     是否为流式调用
    /// </summary>
    [SugarColumn(ColumnName = "is_stream", IsNullable = false)]
    public bool IsStream { get; init; }

    /// <summary>
    ///     本次调用实际使用的渠道 id
    /// </summary>
    [SugarColumn(ColumnName = "channel_id", IsNullable = false)]
    public int ChannelId { get; init; }

    /// <summary>
    ///     渠道名称，由读取方按渠道表回填的展示字段，持久化时本列不参与写入
    /// </summary>
    [SugarColumn(ColumnName = "channel_name", IsNullable = false)]
    public string ChannelName { get; init; } = string.Empty;

    /// <summary>
    ///     本次调用所用的令牌 id
    /// </summary>
    [SugarColumn(ColumnName = "token_id", IsNullable = false)]
    public int TokenId { get; init; }

    /// <summary>
    ///     请求所属的用户分组，计费倍率按它取值
    /// </summary>
    [SugarColumn(ColumnName = "group", IsNullable = false)]
    public string Group { get; init; } = string.Empty;

    /// <summary>
    ///     调用方 IP，仅在用户设置允许记录 IP 时写入，否则为空串
    /// </summary>
    [SugarColumn(ColumnName = "ip", IsNullable = false)]
    public string Ip { get; init; } = string.Empty;

    /// <summary>
    ///     网关为本次请求生成的追踪 id
    /// </summary>
    [SugarColumn(ColumnName = "request_id", Length = 64, IsNullable = false)]
    public string RequestId { get; init; } = string.Empty;

    /// <summary>
    ///     上游返回的请求 id，用于与供应商侧对账
    /// </summary>
    [SugarColumn(ColumnName = "upstream_request_id", Length = 128, IsNullable = false)]
    public string UpstreamRequestId { get; init; } = string.Empty;

    /// <summary>
    ///     结构化附加信息的 JSON 文本，存放缓存命中、计费倍率、操作者身份等非固定字段
    /// </summary>
    [SugarColumn(ColumnName = "other", IsNullable = false)]
    public string Other { get; init; } = string.Empty;
}
