using BrainrotApi.Core.Data.Entity.Gateway;
using SqlSugar;

namespace BrainrotApi.Core.Data.Repository.Gateway;

/// <summary>
/// 订阅订单仓储
/// </summary>
public class SubscriptionOrderRepository(SqlSugarClient db) : RepositoryBase<SubscriptionOrderEntity>(db);
