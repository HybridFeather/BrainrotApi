using BrainrotApi.Core.Data.Entity.Infra;
using SqlSugar;

namespace BrainrotApi.Core.Data.Repository.Infra;

/// <summary>
/// 系统任务的创建与状态流转
/// </summary>
public class SystemTaskRepository(SqlSugarClient db) : RepositoryBase<SystemTaskEntity>(db);
