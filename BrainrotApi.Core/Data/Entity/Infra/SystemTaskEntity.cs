using SqlSugar;

namespace BrainrotApi.Core.Data.Entity.Infra;

/// <summary>
///     系统任务表，一行是一次后台任务的执行记录，或是某个定时任务的最近一次运行
/// </summary>
/// <remarks>
///     对应 new-api: model/system_task.go 的 <c>SystemTask</c>。
///     调度器读某类任务 id 最大的那行来判断下次何时该跑，因此清理历史时必须保留每类的最后一行；
///     <c>active_key</c> 在任务未结束时等于任务类型，配合唯一索引保证同一类任务同时只有一行在跑。
/// </remarks>
[SugarTable("infra_system_tasks")]
public record SystemTaskEntity
{
    /// <summary>
    ///     主键，也是判断任务先后的依据（同一类任务取 id 最大的那行）
    /// </summary>
    [SugarColumn(ColumnName = "id", IsPrimaryKey = true, IsIdentity = true)]
    public long Id { get; init; }

    /// <summary>
    ///     任务业务标识，形如 <c>systask_</c> 加 32 位随机串；锁表与状态更新都以它为准，不认主键
    /// </summary>
    [SugarColumn(ColumnName = "task_id", Length = 64, IsNullable = true)]
    public string TaskId { get; init; } = string.Empty;

    /// <summary>
    ///     任务类型，例如 log_cleanup、channel_test、model_update
    /// </summary>
    [SugarColumn(ColumnName = "type", Length = 64, IsNullable = true)]
    public string Type { get; init; } = string.Empty;

    /// <summary>
    ///     任务状态：pending、running、succeeded、failed
    /// </summary>
    [SugarColumn(ColumnName = "status", Length = 32, IsNullable = true)]
    public string Status { get; init; } = string.Empty;

    /// <summary>
    ///     占位标记，任务未结束时等于任务类型，结束时置空；用于实现同类任务互斥
    /// </summary>
    [SugarColumn(ColumnName = "active_key", Length = 64, IsNullable = true)]
    public string ActiveKey { get; init; } = string.Empty;

    /// <summary>
    ///     任务入参，JSON 文本
    /// </summary>
    [SugarColumn(ColumnName = "payload", ColumnDataType = "text", IsNullable = true)]
    public string Payload { get; init; } = string.Empty;

    /// <summary>
    ///     任务执行中的中间状态，JSON 文本，供中断后接着跑
    /// </summary>
    [SugarColumn(ColumnName = "state", ColumnDataType = "text", IsNullable = true)]
    public string State { get; init; } = string.Empty;

    /// <summary>
    ///     任务执行结果，JSON 文本
    /// </summary>
    [SugarColumn(ColumnName = "result", ColumnDataType = "text", IsNullable = true)]
    public string Result { get; init; } = string.Empty;

    /// <summary>
    ///     失败原因，成功时为空串
    /// </summary>
    [SugarColumn(ColumnName = "error", ColumnDataType = "text", IsNullable = true)]
    public string Error { get; init; } = string.Empty;

    /// <summary>
    ///     当前持有该任务的执行者标识，用于判断租约是否还在自己手里
    /// </summary>
    [SugarColumn(ColumnName = "locked_by", Length = 128, IsNullable = true)]
    public string LockedBy { get; init; } = string.Empty;

    /// <summary>
    ///     创建时间，Unix 秒
    /// </summary>
    [SugarColumn(ColumnName = "created_at", IsNullable = true)]
    public long CreatedAt { get; init; }

    /// <summary>
    ///     更新时间，Unix 秒
    /// </summary>
    [SugarColumn(ColumnName = "updated_at", IsNullable = true)]
    public long UpdatedAt { get; init; }
}