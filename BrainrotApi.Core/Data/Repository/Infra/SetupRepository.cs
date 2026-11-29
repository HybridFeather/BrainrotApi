using BrainrotApi.Core.Data.Entity.Infra;
using SqlSugar;

namespace BrainrotApi.Core.Data.Repository.Infra;

/// <summary>
///     初始化标记的读取
/// </summary>
/// <remarks>
///     对应 new-api: model/setup.go。
/// </remarks>
public class SetupRepository(SqlSugarClient db) : RepositoryBase<SetupEntity>(db);
