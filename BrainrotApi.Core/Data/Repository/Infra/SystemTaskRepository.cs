using BrainrotApi.Core.Data.Entity.Infra;
using SqlSugar;

namespace BrainrotApi.Core.Data.Repository.Infra;

/// <summary>
///     系统任务的创建与状态流转
/// </summary>
/// <remarks>
///     对应 new-api: model/system_task.go。
/// </remarks>
public class SystemTaskRepository(SqlSugarClient db) : RepositoryBase<SystemTaskEntity>(db);
