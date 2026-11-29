using SqlSugar;

namespace BrainrotApi.Core.Data.Entity.Infra;

/// <summary>
///     系统实例表，每个部署的进程占一行，靠定时心跳互相认领存活状态
/// </summary>
/// <remarks>
///     对应 new-api: model/system_instance.go 的 <c>SystemInstance</c>。
///     实例名是主键，所以同一个节点重启后只会覆盖自己那一行；超过 90 秒没刷新心跳的行会被清掉。
/// </remarks>
[SugarTable("infra_system_instances")]
public class SystemInstanceEntity
{
    /// <summary>
    ///     节点名，一个进程一个节点，作为主键唯一标识实例
    /// </summary>
    [SugarColumn(ColumnName = "node_name", Length = 128, IsPrimaryKey = true, IsNullable = false)]
    public string NodeName { get; init; } = string.Empty;

    /// <summary>
    ///     节点自报的运行时信息，JSON 文本
    /// </summary>
    [SugarColumn(ColumnName = "info", ColumnDataType = "text", IsNullable = false)]
    public string Info { get; init; } = string.Empty;

    /// <summary>
    ///     进程启动时间，Unix 秒
    /// </summary>
    [SugarColumn(ColumnName = "started_at", IsNullable = false)]
    public long StartedAt { get; init; }

    /// <summary>
    ///     最近一次心跳时间，Unix 秒；与当前时间相差超过 90 秒即视为离线
    /// </summary>
    [SugarColumn(ColumnName = "last_seen_at", IsNullable = false)]
    public long LastSeenAt { get; init; }

    /// <summary>
    ///     行创建时间，Unix 秒
    /// </summary>
    [SugarColumn(ColumnName = "created_at", IsNullable = false)]
    public long CreatedAt { get; init; }

    /// <summary>
    ///     行更新时间，Unix 秒，每次心跳都会刷新
    /// </summary>
    [SugarColumn(ColumnName = "updated_at", IsNullable = false)]
    public long UpdatedAt { get; init; }
}
