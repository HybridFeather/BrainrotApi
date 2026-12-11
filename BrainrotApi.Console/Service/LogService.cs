using BrainrotApi.Console.Context;
using BrainrotApi.Console.Object.DataTransfer.Log;
using BrainrotApi.Console.Object.View.Log;
using BrainrotApi.Console.Repository.Gateway;
using BrainrotApi.Core.Security;

namespace BrainrotApi.Console.Service;

/// <summary>
/// 使用记录查询
/// </summary>
/// <param name="logger">日志</param>
/// <param name="logRepository">请求日志仓储</param>
/// <param name="userContext">当前请求的用户上下文</param>
public class LogService(
    ILogger<LogService> logger,
    LogRepository logRepository,
    UserContext userContext)
{
    /// <summary>
    /// 分页查询当前用户的使用记录，只含消费日志
    /// </summary>
    /// <param name="request">筛选条件与分页</param>
    /// <returns>当前页数据与符合条件的总条数</returns>
    public async Task<SearchResponse> ListAsync(SearchRequest request)
    {
        var userId = userContext.Id;
        if (userId <= 0) throw new AuthException("未登录");

        var (rows, total) = await logRepository.FindByConditionsAsync(userId, request);

        logger.LogInformation("用户 {UserId} 查询使用记录，命中 {Total} 条", userId, total);

        return new SearchResponse
        {
            Count = total,
            List =
            [
                .. rows.Select(log => new UsageLog
                {
                    Id = log.Id,
                    CreatedAt = log.CreatedAt,
                    TokenName = log.TokenName,
                    ModelName = log.ModelName,
                    Group = log.Group,
                    PromptTokens = log.PromptTokens,
                    CompletionTokens = log.CompletionTokens,
                    Quota = log.Quota,
                    UseTime = log.UseTime,
                    IsStream = log.IsStream
                })
            ]
        };
    }
}
