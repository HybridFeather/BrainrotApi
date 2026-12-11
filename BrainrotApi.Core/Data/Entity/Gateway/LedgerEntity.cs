using SqlSugar;

namespace BrainrotApi.Core.Data.Entity.Gateway;

/// <summary>
/// 余额账本流水：每次余额变动都追加一行，只允许把状态从 open 迁到 settled / reversed
/// </summary>
[SugarTable("gateway_ledgers")]
public record LedgerEntity
{
    /// <summary>
    /// 主键，UUID 文本
    /// </summary>
    [SugarColumn(ColumnName = "id", Length = 36, IsPrimaryKey = true)]
    public string Id { get; init; } = string.Empty;

    /// <summary>
    /// 账户类型：1 钱包、2 订阅账户
    /// </summary>
    [SugarColumn(ColumnName = "account_type", IsNullable = false)]
    public int AccountType { get; init; }

    /// <summary>
    /// 账户 id，钱包对应 users.id
    /// </summary>
    [SugarColumn(ColumnName = "account_id", IsNullable = false)]
    public long AccountId { get; init; }

    /// <summary>
    /// 流水归属用户
    /// </summary>
    [SugarColumn(ColumnName = "user_id", IsNullable = false)]
    public int UserId { get; init; }

    /// <summary>
    /// 流水类型：1 期初、10 预扣、11 结算、12 退款、13 罚款、20 充值
    /// </summary>
    [SugarColumn(ColumnName = "entry_type", IsNullable = false)]
    public int EntryType { get; init; }

    /// <summary>
    /// 本次变动额，正为入账、负为出账
    /// </summary>
    [SugarColumn(ColumnName = "delta", IsNullable = false)]
    public long Delta { get; init; }

    /// <summary>
    /// 变动前余额
    /// </summary>
    [SugarColumn(ColumnName = "balance_before", IsNullable = false)]
    public long BalanceBefore { get; init; }

    /// <summary>
    /// 变动后余额
    /// </summary>
    [SugarColumn(ColumnName = "balance_after", IsNullable = false)]
    public long BalanceAfter { get; init; }

    /// <summary>
    /// 流水状态：open / settled / reversed
    /// </summary>
    [SugarColumn(ColumnName = "status", IsNullable = false)]
    public int Status { get; init; }

    /// <summary>
    /// 幂等键，防止同一笔账重复写入
    /// </summary>
    [SugarColumn(ColumnName = "idempotency_key", Length = 128, IsNullable = false)]
    public string IdempotencyKey { get; init; } = string.Empty;

    /// <summary>
    /// 父流水 id，预扣与结算之间用它串起来
    /// </summary>
    [SugarColumn(ColumnName = "parent_id", Length = 36, IsNullable = false)]
    public string ParentId { get; init; } = string.Empty;

    /// <summary>
    /// 请求 id，把同一请求的多笔流水归到一起
    /// </summary>
    [SugarColumn(ColumnName = "request_id", Length = 64, IsNullable = false)]
    public string RequestId { get; init; } = string.Empty;

    /// <summary>
    /// 关联的令牌
    /// </summary>
    [SugarColumn(ColumnName = "token_id", IsNullable = false)]
    public int TokenId { get; init; }

    /// <summary>
    /// 关联的渠道
    /// </summary>
    [SugarColumn(ColumnName = "channel_id", IsNullable = false)]
    public int ChannelId { get; init; }

    /// <summary>
    /// 计费使用的模型名
    /// </summary>
    [SugarColumn(ColumnName = "model_name", Length = 128, IsNullable = false)]
    public string ModelName { get; init; } = string.Empty;

    /// <summary>
    /// 流水来源类型
    /// </summary>
    [SugarColumn(ColumnName = "source_type", IsNullable = false)]
    public int SourceType { get; init; }

    /// <summary>
    /// 来源业务 id
    /// </summary>
    [SugarColumn(ColumnName = "source_id", Length = 64, IsNullable = false)]
    public string SourceId { get; init; } = string.Empty;

    /// <summary>
    /// 备注
    /// </summary>
    [SugarColumn(ColumnName = "remark", Length = 255, IsNullable = false)]
    public string Remark { get; init; } = string.Empty;

    /// <summary>
    /// 附加信息，JSON 文本
    /// </summary>
    [SugarColumn(ColumnName = "extra", ColumnDataType = "text", IsNullable = true)]
    public string Extra { get; init; } = string.Empty;

    /// <summary>
    /// 创建时间，Unix 秒
    /// </summary>
    [SugarColumn(ColumnName = "created_at", IsNullable = false)]
    public long CreatedAt { get; init; }

    /// <summary>
    /// 结算时间，Unix 秒，0 表示尚未结算
    /// </summary>
    [SugarColumn(ColumnName = "settled_at", IsNullable = false)]
    public long SettledAt { get; init; }
}
