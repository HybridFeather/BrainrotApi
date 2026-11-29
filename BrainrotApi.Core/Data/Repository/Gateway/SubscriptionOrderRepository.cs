using BrainrotApi.Core.Data.Entity.Gateway;
using SqlSugar;

namespace BrainrotApi.Core.Data.Repository.Gateway;

/// <summary>
///     订阅订单仓储
/// </summary>
/// <remarks>
///     对应 new-api: model/subscription.go 的 <c>SubscriptionOrder</c> 部分。
/// </remarks>
public class SubscriptionOrderRepository(SqlSugarClient db) : RepositoryBase<SubscriptionOrderEntity>(db);
