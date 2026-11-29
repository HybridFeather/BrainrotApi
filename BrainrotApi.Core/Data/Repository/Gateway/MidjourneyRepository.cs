using BrainrotApi.Core.Data.Entity.Gateway;
using SqlSugar;

namespace BrainrotApi.Core.Data.Repository.Gateway;

/// <summary>
///     Midjourney 任务查询
/// </summary>
/// <remarks>
///     对应 new-api: model/midjourney.go。
/// </remarks>
public class MidjourneyRepository(SqlSugarClient db) : RepositoryBase<MidjourneyEntity>(db);
