using BrainrotApi.Core.Data.Entity.Gateway;
using SqlSugar;

namespace BrainrotApi.Core.Data.Repository.Gateway;

/// <summary>
///     订阅预扣记录仓储
/// </summary>
/// <remarks>
///     对应 new-api: model/subscription.go 的 <c>SubscriptionPreConsumeRecord</c> 部分。
/// </remarks>
public class SubscriptionPreConsumeRecordRepository(SqlSugarClient db)
    : RepositoryBase<SubscriptionPreConsumeRecordEntity>(db);
