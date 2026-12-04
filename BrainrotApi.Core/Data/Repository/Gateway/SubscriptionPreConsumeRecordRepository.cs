using BrainrotApi.Core.Data.Entity.Gateway;
using SqlSugar;

namespace BrainrotApi.Core.Data.Repository.Gateway;

/// <summary>
/// 订阅预扣记录仓储
/// </summary>
public class SubscriptionPreConsumeRecordRepository(SqlSugarClient db)
    : RepositoryBase<SubscriptionPreConsumeRecordEntity>(db);
