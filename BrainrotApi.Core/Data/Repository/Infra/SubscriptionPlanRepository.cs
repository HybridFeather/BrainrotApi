using BrainrotApi.Core.Data.Entity.Infra;
using SqlSugar;

namespace BrainrotApi.Core.Data.Repository.Infra;

/// <summary>
///     订阅套餐仓储
/// </summary>
/// <remarks>
///     对应 new-api: model/subscription.go 的 <c>SubscriptionPlan</c> 部分。
/// </remarks>
public class SubscriptionPlanRepository(SqlSugarClient db) : RepositoryBase<SubscriptionPlanEntity>(db);
