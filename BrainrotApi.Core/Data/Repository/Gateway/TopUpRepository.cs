using BrainrotApi.Core.Data.Entity.Gateway;
using SqlSugar;

namespace BrainrotApi.Core.Data.Repository.Gateway;

/// <summary>
///     充值订单仓储
/// </summary>
/// <remarks>
///     对应 new-api: model/topup.go。
/// </remarks>
public class TopUpRepository(SqlSugarClient db) : RepositoryBase<TopUpEntity>(db);
