using SqlSugar;

namespace BrainrotApi.Core.Data.Entity.Gateway;

/// <summary>
/// 余额账本的按日汇总：每天每个账户一行，用于对账
/// </summary>
[SugarTable("gateway_ledger_daily")]
public record LedgerDailyEntity
{
    /// <summary>
    /// 主键，UUID 文本
    /// </summary>
    [SugarColumn(ColumnName = "id", Length = 36, IsPrimaryKey = true)]
    public string Id { get; init; } = string.Empty;

    /// <summary>
    /// 账户类型
    /// </summary>
    [SugarColumn(ColumnName = "account_type", IsNullable = false)]
    public int AccountType { get; init; }

    /// <summary>
    /// 账户 id
    /// </summary>
    [SugarColumn(ColumnName = "account_id", IsNullable = false)]
    public long AccountId { get; init; }

    /// <summary>
    /// 业务日期，形如 2026-12-07
    /// </summary>
    [SugarColumn(ColumnName = "biz_date", Length = 10, IsNullable = false)]
    public string BizDate { get; init; } = string.Empty;

    /// <summary>
    /// 期初余额
    /// </summary>
    [SugarColumn(ColumnName = "opening", IsNullable = false)]
    public long Opening { get; init; }

    /// <summary>
    /// 当日入账合计
    /// </summary>
    [SugarColumn(ColumnName = "total_in", IsNullable = false)]
    public long TotalIn { get; init; }

    /// <summary>
    /// 当日出账合计
    /// </summary>
    [SugarColumn(ColumnName = "total_out", IsNullable = false)]
    public long TotalOut { get; init; }

    /// <summary>
    /// 期末余额
    /// </summary>
    [SugarColumn(ColumnName = "closing", IsNullable = false)]
    public long Closing { get; init; }

    /// <summary>
    /// 账户上的实际余额
    /// </summary>
    [SugarColumn(ColumnName = "actual", IsNullable = false)]
    public long Actual { get; init; }

    /// <summary>
    /// 实际余额与按流水推算的差额
    /// </summary>
    [SugarColumn(ColumnName = "difference", IsNullable = false)]
    public long Difference { get; init; }

    /// <summary>
    /// 当日流水条数
    /// </summary>
    [SugarColumn(ColumnName = "entry_count", IsNullable = false)]
    public long EntryCount { get; init; }

    /// <summary>
    /// 对账状态
    /// </summary>
    [SugarColumn(ColumnName = "status", IsNullable = false)]
    public int Status { get; init; }

    /// <summary>
    /// 创建时间，Unix 秒
    /// </summary>
    [SugarColumn(ColumnName = "created_at", IsNullable = false)]
    public long CreatedAt { get; init; }
}
