using BrainrotApi.Core.Data.Entity.Gateway;
using SqlSugar;

namespace BrainrotApi.Core.Data.Repository.Gateway;

/// <summary>
///     异步任务查询
/// </summary>
/// <remarks>
///     对应 new-api: model/task.go。
/// </remarks>
public class TaskRepository(SqlSugarClient db) : RepositoryBase<TaskEntity>(db)
{
    /// <summary>
    ///     按用户与任务状态查询任务，最近提交的排在前面
    /// </summary>
    /// <param name="userId">用户 id，只返回该用户自己的任务</param>
    /// <param name="status">任务状态，如 SUCCESS、FAILURE、IN_PROGRESS</param>
    /// <returns>结果列表，无命中时为空集合</returns>
    public async Task<List<TaskEntity>> ListByUserAndStatusAsync(int userId, string status)
    {
        return await Db.Queryable<TaskEntity>()
            .Where(task => task.UserId == userId && task.Status == status)
            .OrderByDescending(task => task.Id)
            .ToListAsync();
    }
}
