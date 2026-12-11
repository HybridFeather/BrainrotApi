using BrainrotApi.Console.Object.DataTransfer.Log;
using BrainrotApi.Core.Constant;
using BrainrotApi.Core.Data.Entity.Gateway;
using BrainrotApi.Core.Data.Repository;
using SqlSugar;

namespace BrainrotApi.Console.Repository.Gateway;

/// <summary>
/// 请求日志查询
/// </summary>
public class LogRepository(SqlSugarClient db) : RepositoryBase<LogEntity>(db)
{
    /// <summary>
    /// 按用户 id 与时间范围分页查询日志，按 id 倒序返回，最新的在前
    /// </summary>
    /// <param name="userId">日志归属的用户 id</param>
    /// <param name="startTimestamp">起始时间，Unix 秒；传 0 表示不限起点</param>
    /// <param name="endTimestamp">结束时间，Unix 秒；传 0 表示不限终点</param>
    /// <param name="startIndex">跳过的行数，等于页码乘以每页条数</param>
    /// <param name="pageSize">每页条数</param>
    /// <param name="types">只取这些日志类型，为 null 或空集合表示不限类型</param>
    /// <returns>该用户在时间窗口内的日志，无命中时为空集合</returns>
    public async Task<List<LogEntity>> GetUserLogsAsync(int userId, long startTimestamp, long endTimestamp, int startIndex,
        int pageSize, List<LogTypeEnum>? types = null)
    {
        var queryable = Db.Queryable<LogEntity>()
            .Where(log => log.UserId == userId);

        if (startTimestamp != 0)
        {
            queryable.Where(log => log.CreatedAt >= startTimestamp);
        }
        
        if (endTimestamp != 0)
        {
            queryable.Where(log => log.CreatedAt <= endTimestamp);
        }
        if (types is { Count: > 0 })
        {
            queryable.Where(log => types.Contains(log.Type));
        }

        return await queryable
            .OrderBy(log => log.Id, OrderByType.Desc)
            .Skip(startIndex)
            .Take(pageSize)
            .ToListAsync();
    }

    /// <summary>
    /// 查询用户在时间窗口内的全部日志行，供概览做趋势、模型占比与当日汇总
    /// </summary>
    /// <param name="userId">日志归属的用户 id</param>
    /// <param name="startTimestamp">起始时间，Unix 秒</param>
    /// <param name="endTimestamp">结束时间，Unix 秒</param>
    /// <param name="types">只取这些日志类型，为 null 或空集合表示不限类型</param>
    /// <returns>按时间升序排列的日志，无命中时为空集合</returns>
    public async Task<List<LogEntity>> GetUserUsageAsync(int userId, long startTimestamp, long endTimestamp,
        List<LogTypeEnum>? types = null)
    {
        var queryable = Db.Queryable<LogEntity>()
            .Where(log => log.UserId == userId)
            .Where(log => log.CreatedAt >= startTimestamp)
            .Where(log => log.CreatedAt <= endTimestamp);
        if (types is { Count: > 0 })
        {
            queryable.Where(log => types.Contains(log.Type));
        }
        return await queryable
            .OrderByDescending(log => log.CreatedAt)
            .ToListAsync();
    }

    /// <summary>
    /// 统计该用户累计消耗的 token 总数
    /// </summary>
    /// <param name="userId">日志归属的用户 id</param>
    /// <returns>输入与输出 token 的累计和</returns>
    /// <remarks>
    /// 这里是对全表求和，数据量上来后需要改成从按日汇总表取数，
    /// 当前的转发链路还没跑通，先保持实现直白。
    /// </remarks>
    public async Task<long> GetUserTotalTokensAsync(int userId)
    {
        var total = await Db.Queryable<LogEntity>()
            .Where(log => log.UserId == userId)
            .SumAsync(log => log.PromptTokens + log.CompletionTokens);

        return total;
    }

    /// <summary>
    /// 按条件分页查询该用户的使用记录，只取消费日志
    /// </summary>
    /// <param name="userId">日志归属的用户 id</param>
    /// <param name="request">筛选条件与分页</param>
    /// <returns>当前页数据与符合条件的总条数，最新的在前</returns>
    public async Task<(List<LogEntity> list, int totalRecords)> FindByConditionsAsync(int userId,
        SearchRequest request)
    {
        RefAsync<int> count = 0;
        var queryable = Db.Queryable<LogEntity>()
            .Where(log => log.UserId == userId && log.Type == LogTypeEnum.Consume);

        if (!string.IsNullOrEmpty(request.TokenName))
        {
            queryable = queryable.Where(log => request.TokenName.Contains(log.TokenName));
        }

        if (!string.IsNullOrEmpty(request.ModelName))
        {
            queryable = queryable.Where(log => log.ModelName == request.ModelName);
        }

        if (!string.IsNullOrEmpty(request.Group))
        {
            queryable = queryable.Where(log => log.Group == request.Group);
        }

        if (request.StartTime != 0)
        {
            queryable = queryable.Where(log => log.CreatedAt >= request.StartTime);
        }

        if (request.EndTime != 0)
        {
            queryable = queryable.Where(log => log.CreatedAt <= request.EndTime);
        }

        var items = await queryable
            .OrderBy(log => log.Id, OrderByType.Desc)
            .ToPageListAsync(request.Page, request.PageSize, count);

        return (items, count);
    }
}
