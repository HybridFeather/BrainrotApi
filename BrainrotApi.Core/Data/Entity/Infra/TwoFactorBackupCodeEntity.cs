using SqlSugar;

namespace BrainrotApi.Core.Data.Entity.Infra;

/// <summary>
///     两步验证备用码表，一行一个备用码，只存哈希
/// </summary>
/// <remarks>
///     对应 new-api: model/twofa.go 的 <c>TwoFactorBackupCode</c>。
///     备用码原文只在生成时返回一次；校验通过后把 <c>is_used</c> 置真并用条件更新挡住并发重复使用。
/// </remarks>
[SugarTable("infra_two_factor_backup_codes")]
public record TwoFactorBackupCodeEntity
{
    /// <summary>
    ///     主键
    /// </summary>
    [SugarColumn(ColumnName = "id", IsPrimaryKey = true, IsIdentity = true)]
    public int Id { get; init; }

    /// <summary>
    ///     备用码所属用户
    /// </summary>
    [SugarColumn(ColumnName = "user_id", IsNullable = false)]
    public int UserId { get; init; }

    /// <summary>
    ///     备用码的哈希值，用与登录密码相同的方式比对
    /// </summary>
    [SugarColumn(ColumnName = "code_hash", Length = 255, IsNullable = false)]
    public string CodeHash { get; init; } = string.Empty;

    /// <summary>
    ///     是否已经被用掉，已用掉的码不再参与校验
    /// </summary>
    [SugarColumn(ColumnName = "is_used", IsNullable = true)]
    public bool IsUsed { get; init; }

    /// <summary>
    ///     被用掉的时间，未使用为空
    /// </summary>
    [SugarColumn(ColumnName = "used_at", IsNullable = true)]
    public DateTime UsedAt { get; init; }

    /// <summary>
    ///     创建时间
    /// </summary>
    [SugarColumn(ColumnName = "created_at", IsNullable = true)]
    public DateTime CreatedAt { get; init; }

    /// <summary>
    ///     软删时间，重新生成备用码时旧码按硬删处理，软删仅作兼容保留
    /// </summary>
    [SugarColumn(ColumnName = "deleted_at", IsNullable = true)]
    public DateTime? DeletedAt { get; init; }
}