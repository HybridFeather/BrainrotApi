using BrainrotApi.Console.Context;
using BrainrotApi.Console.Object.DataTransfer.Subscription;
using BrainrotApi.Console.Repository.Gateway;
using BrainrotApi.Core.Security;

namespace BrainrotApi.Console.Service;

/// <summary>
/// 我的订阅查询
/// </summary>
/// <param name="logger">日志</param>
/// <param name="subscriptionPlanRepository">订阅套餐仓储</param>
/// <param name="userContext">当前请求的用户上下文</param>
public class SubscriptionService(
    ILogger<SubscriptionService> logger,
    SubscriptionPlanRepository subscriptionPlanRepository,
    UserContext userContext)
{
    /// <summary>
    /// 分页查询当前用户的订阅
    /// </summary>
    /// <param name="request">分页参数</param>
    /// <returns>当前页数据与总条数</returns>
    public async Task<SearchResponse> ListAsync(SearchRequest request)
    {
        var userId = userContext.Id;
        if (userId <= 0) throw new AuthException("未登录");

        var (rows, total) = await subscriptionPlanRepository.FindByConditionsAsync(userId, request);

        logger.LogInformation("用户 {UserId} 查询订阅，命中 {Total} 条", userId, total);

        return new SearchResponse
        {
            Count = total,
            List = [.. rows]
        };
    }
}
