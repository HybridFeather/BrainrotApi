using BrainrotApi.Core.Data.Entity.Gateway;
using SqlSugar;

namespace BrainrotApi.Core.Data.Repository.Gateway;

/// <summary>
/// 签到记录仓储
/// </summary>
public class CheckingRepository(SqlSugarClient db) : RepositoryBase<CheckingEntity>(db);
