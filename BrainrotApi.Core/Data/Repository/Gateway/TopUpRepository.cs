using BrainrotApi.Core.Data.Entity.Gateway;
using SqlSugar;

namespace BrainrotApi.Core.Data.Repository.Gateway;

/// <summary>
/// 充值订单仓储
/// </summary>
public class TopUpRepository(SqlSugarClient db) : RepositoryBase<TopUpEntity>(db);
