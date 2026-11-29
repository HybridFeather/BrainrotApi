using SqlSugar;

namespace BrainrotApi.Core.Data.Entity.Infra;

/// <summary>
///     初始化标记表，最多只有一行，记录系统首次完成初始化的版本与时间
/// </summary>
/// <remarks>
///     对应 new-api: model/setup.go 的 <c>Setup</c>。读不到任何行即表示系统尚未初始化。
/// </remarks>
[SugarTable("infra_setups")]
public record SetupEntity
{
    /// <summary>
    ///     主键
    /// </summary>
    [SugarColumn(ColumnName = "id", IsPrimaryKey = true, IsIdentity = true)]
    public int Id { get; init; }

    /// <summary>
    ///     完成初始化时写入的版本号
    /// </summary>
    [SugarColumn(ColumnName = "version", Length = 50, IsNullable = false)]
    public string Version { get; init; } = string.Empty;

    /// <summary>
    ///     初始化完成时间，Unix 秒
    /// </summary>
    [SugarColumn(ColumnName = "initialized_at", IsNullable = false)]
    public long InitializedAt { get; init; }
}