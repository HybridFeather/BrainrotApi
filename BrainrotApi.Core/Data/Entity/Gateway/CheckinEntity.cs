using SqlSugar;

namespace BrainrotApi.Core.Data.Entity.Gateway;

/// <summary>
///     签到记录表，按用户与日期记录每日签到及其奖励额度，同一用户同一天只能有一条
/// </summary>
/// <remarks>
///     对应 new-api: model/checkin.go 的 <c>Checkin</c>。表名取自
///     model/table_names.go 的 <c>TableGatewayCheckins</c>。
///     同文件里的 <c>CheckinRecord</c> 只是接口返回体，不落库，因此不映射。
/// </remarks>
[SugarTable("gateway_checkins")]
public class CheckinEntity
{
    /// <summary>
    ///     主键
    /// </summary>
    [SugarColumn(ColumnName = "id", IsPrimaryKey = true, IsIdentity = true)]
    public int Id { get; init; }

    /// <summary>
    ///     签到用户 id，与签到日期共同构成唯一约束
    /// </summary>
    [SugarColumn(ColumnName = "user_id", IsNullable = false)]
    public int UserId { get; init; }

    /// <summary>
    ///     签到日期，格式 YYYY-MM-DD
    /// </summary>
    [SugarColumn(ColumnName = "checkin_date", Length = 10, IsNullable = false)]
    public string CheckinDate { get; init; } = string.Empty;

    /// <summary>
    ///     本次签到发放的随机额度奖励
    /// </summary>
    [SugarColumn(ColumnName = "quota_awarded", IsNullable = false)]
    public int QuotaAwarded { get; init; }

    /// <summary>
    ///     签到时间，Unix 秒
    /// </summary>
    [SugarColumn(ColumnName = "created_at", IsNullable = false)]
    public long CreatedAt { get; init; }
}
