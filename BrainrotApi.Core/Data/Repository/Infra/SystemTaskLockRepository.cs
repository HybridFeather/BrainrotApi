using BrainrotApi.Core.Data.Entity.Infra;
using SqlSugar;

namespace BrainrotApi.Core.Data.Repository.Infra;

/// <summary>
/// 系统任务锁的抢占与续租
/// </summary>
public class SystemTaskLockRepository(SqlSugarClient db) : RepositoryBase<SystemTaskLockEntity>(db);
