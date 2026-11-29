using BrainrotApi.Core.Data.Entity.Gateway;
using SqlSugar;

namespace BrainrotApi.Core.Data.Repository.Gateway;

/// <summary>
///     请求日志查询
/// </summary>
/// <remarks>
///     对应 new-api: model/log.go 的查询部分。这里只放置日志列表需要的方法。
/// </remarks>
public class LogRepository(SqlSugarClient db) : RepositoryBase<LogEntity>(db)
{
    /// <summary>
    ///     按用户 id 与时间范围分页查询日志，按 id 倒序返回，最新的在前
    /// </summary>
    /// <param name="userId">日志归属的用户 id</param>
    /// <param name="startTimestamp">起始时间，Unix 秒；传 0 表示不限起点</param>
    /// <param name="endTimestamp">结束时间，Unix 秒；传 0 表示不限终点</param>
    /// <param name="startIndex">跳过的行数，等于页码乘以每页条数</param>
    /// <param name="pageSize">每页条数</param>
    /// <returns>该用户在时间窗口内的日志，无命中时为空集合</returns>
    public async Task<List<LogEntity>> GetUserLogsAsync(int userId, long startTimestamp, long endTimestamp, int startIndex,
        int pageSize)
    {
        return await Db.Queryable<LogEntity>()
            .Where(log => log.UserId == userId)
            .WhereIF(startTimestamp != 0, log => log.CreatedAt >= startTimestamp)
            .WhereIF(endTimestamp != 0, log => log.CreatedAt <= endTimestamp)
            .OrderBy(log => log.Id, OrderByType.Desc)
            .Skip(startIndex)
            .Take(pageSize)
            .ToListAsync();
    }
}
