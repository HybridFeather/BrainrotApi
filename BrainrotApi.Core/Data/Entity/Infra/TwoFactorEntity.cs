using SqlSugar;

namespace BrainrotApi.Core.Data.Entity.Infra;

/// <summary>
///     用户两步验证设置表，保存 TOTP 密钥与失败锁定状态
/// </summary>
/// <remarks>
///     对应 new-api: model/twofa.go 的 <c>TwoFactor</c>。
///     <c>secret</c> 是不返回给前端的 TOTP 密钥；一行存在但 <c>is_enabled</c> 为假表示配置未完成。
/// </remarks>
[SugarTable("infra_two_factors")]
public record TwoFactorEntity
{
    /// <summary>
    ///     主键
    /// </summary>
    [SugarColumn(ColumnName = "id", IsPrimaryKey = true, IsIdentity = true)]
    public int Id { get; init; }

    /// <summary>
    ///     所属用户，唯一索引保证一个用户只有一条两步验证设置
    /// </summary>
    [SugarColumn(ColumnName = "user_id", IsNullable = false)]
    public int UserId { get; init; }

    /// <summary>
    ///     TOTP 密钥，绝不能下发给前端
    /// </summary>
    [SugarColumn(ColumnName = "secret", Length = 255, IsNullable = false)]
    public string Secret { get; init; } = string.Empty;

    /// <summary>
    ///     是否已完成启用；未启用时校验一律不通过
    /// </summary>
    [SugarColumn(ColumnName = "is_enabled", IsNullable = true)]
    public bool IsEnabled { get; init; }

    /// <summary>
    ///     连续校验失败次数，达到上限后开始锁定
    /// </summary>
    [SugarColumn(ColumnName = "failed_attempts", IsNullable = true)]
    public int FailedAttempts { get; init; }

    /// <summary>
    ///     锁定截止时间，为空表示当前未锁定
    /// </summary>
    [SugarColumn(ColumnName = "locked_until", IsNullable = true)]
    public DateTime LockedUntil { get; init; }

    /// <summary>
    ///     最近一次校验通过的时间
    /// </summary>
    [SugarColumn(ColumnName = "last_used_at", IsNullable = true)]
    public DateTime LastUsedAt { get; init; }

    /// <summary>
    ///     创建时间
    /// </summary>
    [SugarColumn(ColumnName = "created_at", IsNullable = true)]
    public DateTime CreatedAt { get; init; }

    /// <summary>
    ///     更新时间
    /// </summary>
    [SugarColumn(ColumnName = "updated_at", IsNullable = true)]
    public DateTime UpdatedAt { get; init; }

    /// <summary>
    ///     软删时间，非空表示该设置已删除
    /// </summary>
    [SugarColumn(ColumnName = "deleted_at", IsNullable = true)]
    public DateTime? DeletedAt { get; init; }
}