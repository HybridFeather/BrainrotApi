using BrainrotApi.Core.Data.Entity.Gateway;
using SqlSugar;

namespace BrainrotApi.Core.Data.Repository.Gateway;

/// <summary>
/// 用户订阅实例仓储
/// </summary>
public class UserSubscriptionRepository(SqlSugarClient db) : RepositoryBase<UserSubscriptionEntity>(db);
