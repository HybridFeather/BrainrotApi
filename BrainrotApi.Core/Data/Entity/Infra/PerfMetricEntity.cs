using SqlSugar;

namespace BrainrotApi.Core.Data.Entity.Infra;

/// <summary>
///     中转性能指标表，按模型、分组与时间桶累计延迟、首字耗时与输出吞吐，供模型广场展示真实性能
/// </summary>
/// <remarks>
///     对应 new-api: model/perf_metric.go 的 <c>PerfMetric</c>。模型 + 分组 + 时间桶构成唯一键，
///     写入走冲突即累加，因此表里只存累加值，不存单次采样。
/// </remarks>
[SugarTable("infra_perf_metrics")]
public class PerfMetricEntity
{
    /// <summary>
    ///     主键
    /// </summary>
    [SugarColumn(ColumnName = "id", IsPrimaryKey = true, IsIdentity = true)]
    public int Id { get; init; }

    /// <summary>
    ///     被统计的模型名称
    /// </summary>
    [SugarColumn(ColumnName = "model_name", Length = 128, IsNullable = false)]
    public string ModelName { get; init; } = string.Empty;

    /// <summary>
    ///     统计所属的用户分组，列名是 PostgreSQL 保留字，查询时需按方言加引号
    /// </summary>
    [SugarColumn(ColumnName = "group", Length = 64, IsNullable = false)]
    public string Group { get; init; } = string.Empty;

    /// <summary>
    ///     时间桶起点，Unix 秒
    /// </summary>
    [SugarColumn(ColumnName = "bucket_ts", IsNullable = false)]
    public long BucketTs { get; init; }

    /// <summary>
    ///     桶内累计请求数
    /// </summary>
    [SugarColumn(ColumnName = "request_count", IsNullable = false)]
    public long RequestCount { get; init; }

    /// <summary>
    ///     桶内累计成功请求数
    /// </summary>
    [SugarColumn(ColumnName = "success_count", IsNullable = false)]
    public long SuccessCount { get; init; }

    /// <summary>
    ///     桶内累计总延迟，单位毫秒
    /// </summary>
    [SugarColumn(ColumnName = "total_latency_ms", IsNullable = false)]
    public long TotalLatencyMs { get; init; }

    /// <summary>
    ///     桶内累计首字延迟，单位毫秒；除以样本数得到平均首字耗时
    /// </summary>
    [SugarColumn(ColumnName = "ttft_sum_ms", IsNullable = false)]
    public long TtftSumMs { get; init; }

    /// <summary>
    ///     桶内首字延迟的样本数
    /// </summary>
    [SugarColumn(ColumnName = "ttft_count", IsNullable = false)]
    public long TtftCount { get; init; }

    /// <summary>
    ///     桶内累计上游输出 token 数，用于折算吞吐
    /// </summary>
    [SugarColumn(ColumnName = "output_tokens", IsNullable = false)]
    public long OutputTokens { get; init; }

    /// <summary>
    ///     桶内累计生成阶段耗时，单位毫秒
    /// </summary>
    [SugarColumn(ColumnName = "generation_ms", IsNullable = false)]
    public long GenerationMs { get; init; }
}