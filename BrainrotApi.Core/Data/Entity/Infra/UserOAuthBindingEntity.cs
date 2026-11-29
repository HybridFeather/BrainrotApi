using SqlSugar;

namespace BrainrotApi.Core.Data.Entity.Infra;

/// <summary>
///     用户与自定义 OAuth 提供方的绑定表，一行代表一个用户在某个提供方上的绑定
/// </summary>
/// <remarks>
///     对应 new-api: model/user_oauth_binding.go 的 <c>UserOAuthBinding</c>。
///     两条唯一索引分别保证"每个用户在每个提供方上只绑一个账号"和"每个提供方侧账号只能属于一个用户"。
/// </remarks>
[SugarTable("infra_user_oauth_bindings")]
public record UserOAuthBindingEntity
{
    /// <summary>
    ///     主键
    /// </summary>
    [SugarColumn(ColumnName = "id", IsPrimaryKey = true, IsIdentity = true)]
    public int Id { get; init; }

    /// <summary>
    ///     本站用户
    /// </summary>
    [SugarColumn(ColumnName = "user_id", IsNullable = false)]
    public int UserId { get; init; }

    /// <summary>
    ///     自定义 OAuth 提供方
    /// </summary>
    [SugarColumn(ColumnName = "provider_id", IsNullable = false)]
    public int ProviderId { get; init; }

    /// <summary>
    ///     提供方侧的用户标识，同一提供方内只能被一个本站用户占用
    /// </summary>
    [SugarColumn(ColumnName = "provider_user_id", Length = 256, IsNullable = false)]
    public string ProviderUserId { get; init; } = string.Empty;

    /// <summary>
    ///     创建时间
    /// </summary>
    [SugarColumn(ColumnName = "created_at", IsNullable = true)]
    public DateTime CreatedAt { get; init; }
}