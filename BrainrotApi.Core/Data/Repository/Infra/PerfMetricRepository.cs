using BrainrotApi.Core.Data.Entity.Infra;
using SqlSugar;

namespace BrainrotApi.Core.Data.Repository.Infra;

/// <summary>
/// 性能指标读写
/// </summary>
public class PerfMetricRepository(SqlSugarClient db) : RepositoryBase<PerfMetricEntity>(db);
