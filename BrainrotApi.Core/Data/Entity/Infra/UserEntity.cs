using BrainrotApi.Core.Constant;
using SqlSugar;

namespace BrainrotApi.Core.Data.Entity.Infra;

/// <summary>
///     用户表，只映射鉴权需要的列
/// </summary>
/// <remarks>
///     对应 new-api: model/user.go 的 <c>User</c>。<c>group</c> 是 PostgreSQL 保留字，
///     且鉴权链路不需要它，因此暂不映射。
/// </remarks>
[SugarTable("infra_users")]
public class UserEntity
{
    /// <summary>
    ///     主键
    /// </summary>
    [SugarColumn(ColumnName = "id", IsPrimaryKey = true, IsIdentity = true)]
    public int Id { get; init; }

    /// <summary>
    ///     用户名
    /// </summary>
    [SugarColumn(ColumnName = "username", Length = 64, IsNullable = false)]
    public string Username { get; init; } = string.Empty;

    /// <summary>
    ///     密码哈希
    /// </summary>
    [SugarColumn(ColumnName = "password", Length = 256, IsNullable = false)]
    public string Password { get; init; } = string.Empty;

    /// <summary>
    ///     显示名
    /// </summary>
    [SugarColumn(ColumnName = "display_name", Length = 64, IsNullable = true)]
    public string DisplayName { get; init; } = string.Empty;

    /// <summary>
    ///     旧版等级值，已被 role_id 取代，仅为兼容存量数据保留
    /// </summary>
    [SugarColumn(ColumnName = "role", IsNullable = false)]
    public int Role { get; init; } = Roles.Common;

    /// <summary>
    ///     权威角色绑定
    /// </summary>
    [SugarColumn(ColumnName = "role_id", IsNullable = false)]
    public int RoleId { get; init; }

    /// <summary>
    ///     用户状态
    /// </summary>
    [SugarColumn(ColumnName = "status", IsNullable = false)]
    public UserStatus Status { get; init; } = UserStatus.Enabled;

    /// <summary>
    ///     邮箱
    /// </summary>
    [SugarColumn(ColumnName = "email", Length = 128, IsNullable = true)]
    public string Email { get; init; } = string.Empty;

    /// <summary>
    ///     剩余额度
    /// </summary>
    [SugarColumn(ColumnName = "quota", IsNullable = false)]
    public int Quota { get; init; }

    /// <summary>
    ///     已用额度
    /// </summary>
    [SugarColumn(ColumnName = "used_quota", IsNullable = false)]
    public int UsedQuota { get; init; }

    /// <summary>
    ///     请求次数
    /// </summary>
    [SugarColumn(ColumnName = "request_count", IsNullable = false)]
    public int RequestCount { get; init; }

    /// <summary>
    ///     用户设置，JSON 文本
    /// </summary>
    [SugarColumn(ColumnName = "setting", ColumnDataType = "text", IsNullable = true)]
    public string Setting { get; init; } = string.Empty;

    /// <summary>
    ///     创建时间，Unix 秒
    /// </summary>
    [SugarColumn(ColumnName = "created_at", IsNullable = false)]
    public long CreatedAt { get; init; }

    /// <summary>
    ///     最后登录时间，Unix 秒
    /// </summary>
    [SugarColumn(ColumnName = "last_login_at", IsNullable = false)]
    public long LastLoginAt { get; init; }

    /// <summary>
    ///     认证版本，改密码/改权限时自增，用于让旧凭证立即失效
    /// </summary>
    [SugarColumn(ColumnName = "auth_version", IsNullable = false)]
    public long AuthVersion { get; init; }

    /// <summary>
    ///     软删时间
    /// </summary>
    [SugarColumn(ColumnName = "deleted_at", IsNullable = true)]
    public DateTime? DeletedAt { get; init; }
}
