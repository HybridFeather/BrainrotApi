using SqlSugar;

namespace BrainrotApi.Core.Data.Entity.Gateway;

/// <summary>
///     按小时聚合的用量统计表，供仪表盘的流量柱状图、模型排行与分组统计取数
/// </summary>
/// <remarks>
///     对应 new-api: model/usedata.go 的 <c>QuotaData</c>。写入前先按用户、用户名、模型、
///     小时、分组、令牌、渠道、节点八元组在内存里累加，再由后台任务合并进库。
/// </remarks>
[SugarTable("gateway_quota_data")]
public class QuotaDataEntity
{
    /// <summary>
    ///     主键
    /// </summary>
    [SugarColumn(ColumnName = "id", IsPrimaryKey = true, IsIdentity = true)]
    public int Id { get; init; }

    /// <summary>
    ///     统计归属的用户 id
    /// </summary>
    [SugarColumn(ColumnName = "user_id", IsNullable = false)]
    public int UserId { get; init; }

    /// <summary>
    ///     统计归属的用户名
    /// </summary>
    [SugarColumn(ColumnName = "username", Length = 64, IsNullable = false)]
    public string Username { get; init; } = string.Empty;

    /// <summary>
    ///     被统计的模型名称
    /// </summary>
    [SugarColumn(ColumnName = "model_name", Length = 64, IsNullable = false)]
    public string ModelName { get; init; } = string.Empty;

    /// <summary>
    ///     统计时段起点，按 3600 秒取整后的 Unix 秒
    /// </summary>
    [SugarColumn(ColumnName = "created_at", IsNullable = false)]
    public long CreatedAt { get; init; }

    /// <summary>
    ///     本次调用使用的用户分组
    /// </summary>
    [SugarColumn(ColumnName = "use_group", Length = 64, IsNullable = false)]
    public string UseGroup { get; init; } = string.Empty;

    /// <summary>
    ///     使用过的令牌 id
    /// </summary>
    [SugarColumn(ColumnName = "token_id", IsNullable = false)]
    public int TokenId { get; init; }

    /// <summary>
    ///     命中的渠道 id
    /// </summary>
    [SugarColumn(ColumnName = "channel_id", IsNullable = false)]
    public int ChannelId { get; init; }

    /// <summary>
    ///     产生这条统计的节点名，多节点部署时用于区分来源
    /// </summary>
    [SugarColumn(ColumnName = "node_name", Length = 64, IsNullable = false)]
    public string NodeName { get; init; } = string.Empty;

    /// <summary>
    ///     该时段消耗的 token 总数
    /// </summary>
    [SugarColumn(ColumnName = "token_used", IsNullable = false)]
    public int TokenUsed { get; init; }

    /// <summary>
    ///     该时段的请求次数
    /// </summary>
    [SugarColumn(ColumnName = "count", IsNullable = false)]
    public int Count { get; init; }

    /// <summary>
    ///     该时段消耗的额度
    /// </summary>
    [SugarColumn(ColumnName = "quota", IsNullable = false)]
    public int Quota { get; init; }

    /// <summary>
    ///     命中提示缓存的读入 token 数
    /// </summary>
    [SugarColumn(ColumnName = "cache_read_tokens", IsNullable = false)]
    public long CacheReadTokens { get; init; }

    /// <summary>
    ///     写入提示缓存的 token 数
    /// </summary>
    [SugarColumn(ColumnName = "cache_creation_tokens", IsNullable = false)]
    public long CacheCreationTokens { get; init; }
}
