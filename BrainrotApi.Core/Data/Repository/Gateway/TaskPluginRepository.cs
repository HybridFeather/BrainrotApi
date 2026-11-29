using BrainrotApi.Core.Data.Entity.Gateway;
using SqlSugar;

namespace BrainrotApi.Core.Data.Repository.Gateway;

/// <summary>
///     任务插件版本查询
/// </summary>
/// <remarks>
///     对应 new-api: model/task_plugin.go。
/// </remarks>
public class TaskPluginRepository(SqlSugarClient db) : RepositoryBase<TaskPluginEntity>(db);
