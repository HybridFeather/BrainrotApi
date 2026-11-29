using SqlSugar;

namespace BrainrotApi.Core.Data.Entity.Infra;

/// <summary>
///     外部身份认领表，记录某个提供方签发的身份由哪个本站用户持有
/// </summary>
/// <remarks>
///     对应 new-api: model/external_identity_claim.go 的 <c>ExternalIdentityClaim</c>。
///     两条唯一索引让"提供方身份"和"用户在提供方上的名额"各自单主，不依赖先查后写的竞态序列。
/// </remarks>
[SugarTable("infra_external_identity_claims")]
public record ExternalIdentityClaimEntity
{
    /// <summary>
    ///     主键
    /// </summary>
    [SugarColumn(ColumnName = "id", IsPrimaryKey = true, IsIdentity = true)]
    public long Id { get; init; }

    /// <summary>
    ///     外部身份提供方，例如 telegram
    /// </summary>
    [SugarColumn(ColumnName = "provider", Length = 32, IsNullable = false)]
    public string Provider { get; init; } = string.Empty;

    /// <summary>
    ///     提供方侧的用户标识，在同一提供方内唯一
    /// </summary>
    [SugarColumn(ColumnName = "subject", Length = 128, IsNullable = false)]
    public string Subject { get; init; } = string.Empty;

    /// <summary>
    ///     认领该身份的本站用户，同一提供方下每个用户只占一个名额
    /// </summary>
    [SugarColumn(ColumnName = "user_id", IsNullable = false)]
    public int UserId { get; init; }

    /// <summary>
    ///     认领时间
    /// </summary>
    [SugarColumn(ColumnName = "created_at", IsNullable = true)]
    public DateTime CreatedAt { get; init; }
}