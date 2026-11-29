using BrainrotApi.Core.Data.Entity.Gateway;
using SqlSugar;

namespace BrainrotApi.Core.Data.Repository.Gateway;

/// <summary>
///     签到记录仓储
/// </summary>
/// <remarks>
///     对应 new-api: model/checkin.go。
/// </remarks>
public class CheckinRepository(SqlSugarClient db) : RepositoryBase<CheckinEntity>(db);
