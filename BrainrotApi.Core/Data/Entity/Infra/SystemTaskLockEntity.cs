using SqlSugar;

namespace BrainrotApi.Core.Data.Entity.Infra;

/// <summary>
///     系统任务锁表，每种任务类型最多一行，记录该类型当前被哪个执行者锁着
/// </summary>
/// <remarks>
///     对应 new-api: model/system_task.go 的 <c>SystemTaskLock</c>。
///     锁的粒度是任务类型而不是单条任务；拿到锁的节点才有资格把 pending 任务改成 running。
///     <c>locked_until</c> 到期后其他节点可以直接抢占，靠更新时带 <c>locked_until &lt; 当前时间</c> 的条件保证只有一个赢家。
/// </remarks>
[SugarTable("infra_system_task_locks")]
public class SystemTaskLockEntity
{
    /// <summary>
    ///     任务类型，同时是主键，因此一种类型只能存在一把锁
    /// </summary>
    [SugarColumn(ColumnName = "type", Length = 64, IsPrimaryKey = true, IsNullable = false)]
    public string Type { get; init; } = string.Empty;

    /// <summary>
    ///     被锁定的任务业务标识
    /// </summary>
    [SugarColumn(ColumnName = "task_id", Length = 64, IsNullable = false)]
    public string TaskId { get; init; } = string.Empty;

    /// <summary>
    ///     持锁的执行者标识
    /// </summary>
    [SugarColumn(ColumnName = "locked_by", Length = 128, IsNullable = false)]
    public string LockedBy { get; init; } = string.Empty;

    /// <summary>
    ///     租约到期时间，Unix 秒；不晚于当前时间就视为锁已失效
    /// </summary>
    [SugarColumn(ColumnName = "locked_until", IsNullable = false)]
    public long LockedUntil { get; init; }

    /// <summary>
    ///     更新时间，Unix 秒，每次续租都会刷新
    /// </summary>
    [SugarColumn(ColumnName = "updated_at", IsNullable = false)]
    public long UpdatedAt { get; init; }
}
