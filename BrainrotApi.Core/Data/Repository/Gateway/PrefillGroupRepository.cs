using BrainrotApi.Core.Data.Entity.Gateway;
using SqlSugar;

namespace BrainrotApi.Core.Data.Repository.Gateway;

/// <summary>
///     预填组查询
/// </summary>
/// <remarks>
///     对应 new-api: model/prefill_group.go。
/// </remarks>
public class PrefillGroupRepository(SqlSugarClient db) : RepositoryBase<PrefillGroupEntity>(db);
