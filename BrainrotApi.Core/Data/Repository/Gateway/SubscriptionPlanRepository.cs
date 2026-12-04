using BrainrotApi.Core.Data.Entity.Gateway;
using SqlSugar;

namespace BrainrotApi.Core.Data.Repository.Gateway;

/// <summary>
/// 订阅套餐仓储
/// </summary>
public class SubscriptionPlanRepository(SqlSugarClient db) : RepositoryBase<SubscriptionPlanEntity>(db);
