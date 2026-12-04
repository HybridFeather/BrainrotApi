using BrainrotApi.Core.Data.Entity.Infra;
using SqlSugar;

namespace BrainrotApi.Core.Data.Repository.Infra;

/// <summary>
/// 初始化标记的读取
/// </summary>
public class SetupRepository(SqlSugarClient db) : RepositoryBase<SetupEntity>(db);
