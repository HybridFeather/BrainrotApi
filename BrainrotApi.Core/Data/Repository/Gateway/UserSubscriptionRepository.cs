using BrainrotApi.Core.Data.Entity.Gateway;
using SqlSugar;

namespace BrainrotApi.Core.Data.Repository.Gateway;

/// <summary>
///     用户订阅实例仓储
/// </summary>
/// <remarks>
///     对应 new-api: model/subscription.go 的 <c>UserSubscription</c> 部分。
/// </remarks>
public class UserSubscriptionRepository(SqlSugarClient db) : RepositoryBase<UserSubscriptionEntity>(db);
