using BrainrotApi.Core.Data.Entity.Infra;
using SqlSugar;

namespace BrainrotApi.Core.Data.Repository.Infra;

/// <summary>
///     性能指标读写
/// </summary>
/// <remarks>
///     对应 new-api: model/perf_metric.go。
/// </remarks>
public class PerfMetricRepository(SqlSugarClient db) : RepositoryBase<PerfMetricEntity>(db);
