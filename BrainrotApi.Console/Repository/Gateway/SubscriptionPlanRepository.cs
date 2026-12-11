using BrainrotApi.Console.Object.DataTransfer.Subscription;
using BrainrotApi.Console.Object.View.Subscription;
using BrainrotApi.Core.Data.Entity.Gateway;
using BrainrotApi.Core.Data.Repository;
using SqlSugar;

namespace BrainrotApi.Console.Repository.Gateway;

/// <summary>
/// 订阅套餐查询
/// </summary>
public class SubscriptionPlanRepository(SqlSugarClient db) : RepositoryBase<SubscriptionPlanEntity>(db)
{
    /// <summary>
    /// 分页查询某个用户的订阅，连带套餐标题一起取出，最新的在前
    /// </summary>
    /// <remarks>
    /// 订阅表只存 plan_id，标题在套餐表。inner join 是对称的，从套餐侧驱动与从订阅侧驱动
    /// 得到的是同一批行，选套餐侧只是为了让驱动表落在本仓储对应的表上。
    /// </remarks>
    /// <param name="userId">订阅归属的用户 id</param>
    /// <param name="request">分页参数</param>
    /// <returns>当前页数据与总条数</returns>
    public async Task<(List<SubscriptionItem> list, int totalRecords)> FindByConditionsAsync(int userId,
        SearchRequest request)
    {
        RefAsync<int> count = 0;
        var items = await Db.Queryable<SubscriptionPlanEntity>()
            .InnerJoin<UserSubscriptionEntity>((plan, subscription) => subscription.PlanId == plan.Id)
            .Where((plan, subscription) => subscription.UserId == userId)
            .OrderBy((plan, subscription) => subscription.Id, OrderByType.Desc)
            .Select((plan, subscription) => new SubscriptionItem
            {
                Id = subscription.Id,
                PlanTitle = plan.Title,
                Status = subscription.Status,
                AmountTotal = subscription.AmountTotal,
                AmountUsed = subscription.AmountUsed,
                StartTime = subscription.StartTime,
                EndTime = subscription.EndTime,
                Source = subscription.Source,
                CreatedAt = subscription.CreatedAt
            })
            .ToPageListAsync(request.Page, request.PageSize, count);

        return (items, count);
    }
}
