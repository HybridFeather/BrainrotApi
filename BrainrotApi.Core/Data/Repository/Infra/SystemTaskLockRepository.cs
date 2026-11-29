using BrainrotApi.Core.Data.Entity.Infra;
using SqlSugar;

namespace BrainrotApi.Core.Data.Repository.Infra;

/// <summary>
///     系统任务锁的抢占与续租
/// </summary>
/// <remarks>
///     对应 new-api: model/system_task.go 的 <c>SystemTaskLock</c> 部分。
/// </remarks>
public class SystemTaskLockRepository(SqlSugarClient db) : RepositoryBase<SystemTaskLockEntity>(db);
