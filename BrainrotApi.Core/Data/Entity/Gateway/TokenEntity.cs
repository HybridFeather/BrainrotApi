using BrainrotApi.Core.Constant;
using SqlSugar;

namespace BrainrotApi.Core.Data.Entity.Gateway;

/// <summary>
/// 令牌表，存每个用户签发的 API 令牌及其额度、状态与可用模型限制
/// </summary>
[SugarTable("gateway_tokens")]
public record TokenEntity
{
    /// <summary>
    /// 主键
    /// </summary>
    [SugarColumn(ColumnName = "id", IsPrimaryKey = true, IsIdentity = true)]
    public int Id { get; init; }

    /// <summary>
    /// 令牌所属用户，令牌按用户隔离，查询时总带上它以免越权
    /// </summary>
    [SugarColumn(ColumnName = "user_id", IsNullable = true)]
    public int UserId { get; init; }

    /// <summary>
    /// 令牌明文的 SHA-256 指纹，唯一索引落在这里，认证按它等值查库；对前端完全不可见
    /// </summary>
    [SugarColumn(ColumnName = "key_hash", Length = 64, IsNullable = true)]
    public string KeyHash { get; init; } = string.Empty;

    /// <summary>
    /// 明文末 4 位，明文存储，只用于在一堆同形令牌里认出是哪一条
    /// </summary>
    [SugarColumn(ColumnName = "key_hint", Length = 8, IsNullable = true)]
    public string KeyHint { get; init; } = string.Empty;

    /// <summary>
    /// 令牌状态：启用、已禁用、已过期或额度耗尽
    /// </summary>
    [SugarColumn(ColumnName = "status", IsNullable = true)]
    public TokenStatusEnum Status { get; init; }

    /// <summary>
    /// 令牌名称，由用户自取，只用于界面识别
    /// </summary>
    [SugarColumn(ColumnName = "name", IsNullable = true)]
    public string Name { get; init; } = string.Empty;

    /// <summary>
    /// 创建时间，Unix 秒
    /// </summary>
    [SugarColumn(ColumnName = "created_time", IsNullable = true)]
    public long CreatedTime { get; init; }

    /// <summary>
    /// 最后一次使用时间，Unix 秒，每次扣费都会刷新
    /// </summary>
    [SugarColumn(ColumnName = "accessed_time", IsNullable = true)]
    public long AccessedTime { get; init; }

    /// <summary>
    /// 过期时间，Unix 秒，-1 表示永不过期
    /// </summary>
    [SugarColumn(ColumnName = "expired_time", IsNullable = true)]
    public long ExpiredTime { get; init; }

    /// <summary>
    /// 剩余额度
    /// </summary>
    [SugarColumn(ColumnName = "remain_quota", IsNullable = true)]
    public int RemainQuota { get; init; }

    /// <summary>
    /// 是否不限额度，为真时余额不参与可用性校验
    /// </summary>
    [SugarColumn(ColumnName = "unlimited_quota", IsNullable = true)]
    public bool UnlimitedQuota { get; init; }

    /// <summary>
    /// 是否启用模型白名单，关闭时该令牌可调任意模型
    /// </summary>
    [SugarColumn(ColumnName = "model_limits_enabled", IsNullable = true)]
    public bool ModelLimitsEnabled { get; init; }

    /// <summary>
    /// 可用模型清单，逗号分隔的文本
    /// </summary>
    [SugarColumn(ColumnName = "model_limits", ColumnDataType = "text", IsNullable = true)]
    public string ModelLimits { get; init; } = string.Empty;

    /// <summary>
    /// 允许调用来源的 IP 清单，换行分隔；为空表示不限制来源
    /// </summary>
    [SugarColumn(ColumnName = "allow_ips", IsNullable = true)]
    public string AllowIps { get; init; } = string.Empty;

    /// <summary>
    /// 累计已用额度
    /// </summary>
    [SugarColumn(ColumnName = "used_quota", IsNullable = true)]
    public int UsedQuota { get; init; }

    /// <summary>
    /// 令牌所属分组，决定计费倍率
    /// </summary>
    [SugarColumn(ColumnName = "group", IsNullable = true)]
    public string Group { get; init; } = string.Empty;
    
    /// <summary>
    /// 是否允许跨分组重试，仅在 auto 分组下生效
    /// </summary>
    [SugarColumn(ColumnName = "cross_group_retry", IsNullable = true)]
    public bool CrossGroupRetry { get; init; }

    /// <summary>
    /// auto 分组可用的候选分组，JSON 数组文本
    /// </summary>
    [SugarColumn(ColumnName = "auto_groups", ColumnDataType = "text", IsNullable = true)]
    public string AutoGroups { get; init; } = string.Empty;

    /// <summary>
    /// 软删时间，非空表示该令牌已删除
    /// </summary>
    [SugarColumn(ColumnName = "deleted_at", IsNullable = true)]
    public DateTime? DeletedAt { get; init; }

    /// <summary>
    /// 是否允许用该令牌查询所属用户的额度；新建令牌默认开启，升级前建的令牌默认关闭
    /// </summary>
    [SugarColumn(ColumnName = "allow_user_quota_query", IsNullable = true)]
    public bool AllowUserQuotaQuery { get; init; }
}