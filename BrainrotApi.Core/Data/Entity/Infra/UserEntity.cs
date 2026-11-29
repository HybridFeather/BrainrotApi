using BrainrotApi.Core.Constant;
using SqlSugar;

namespace BrainrotApi.Core.Data.Entity.Infra;

/// <summary>
///     用户表
/// </summary>
/// <remarks>
///     对应 new-api: model/user.go 的 <c>User</c>。
///     这里只映射落库的列；<c>HasPassword</c>、<c>OriginalPassword</c>、<c>VerificationCode</c>、
///     <c>AdminPermissions</c> 在 Go 里标了 <c>gorm:"-:all"</c>，不是数据库列，因此不映射。
/// </remarks>
[SugarTable("infra_users")]
public record UserEntity
{
    /// <summary>
    ///     主键
    /// </summary>
    [SugarColumn(ColumnName = "id", IsPrimaryKey = true, IsIdentity = true)]
    public int Id { get; init; }

    /// <summary>
    ///     用户名
    /// </summary>
    [SugarColumn(ColumnName = "username", Length = 64, IsNullable = true)]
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
    [SugarColumn(ColumnName = "role", IsNullable = true)]
    public int Role { get; init; } = Roles.Common;

    /// <summary>
    ///     权威角色绑定
    /// </summary>
    [SugarColumn(ColumnName = "role_id", IsNullable = false)]
    public int RoleId { get; init; }

    /// <summary>
    ///     用户状态
    /// </summary>
    [SugarColumn(ColumnName = "status", IsNullable = true)]
    public UserStatus Status { get; init; } = UserStatus.Enabled;

    /// <summary>
    ///     邮箱
    /// </summary>
    [SugarColumn(ColumnName = "email", Length = 128, IsNullable = true)]
    public string Email { get; init; } = string.Empty;

    /// <summary>
    ///     绑定的 GitHub 账号标识
    /// </summary>
    [SugarColumn(ColumnName = "github_id", IsNullable = true)]
    public string GitHubId { get; init; } = string.Empty;

    /// <summary>
    ///     绑定的 Discord 账号标识
    /// </summary>
    [SugarColumn(ColumnName = "discord_id", IsNullable = true)]
    public string DiscordId { get; init; } = string.Empty;

    /// <summary>
    ///     绑定的 OIDC 账号标识
    /// </summary>
    [SugarColumn(ColumnName = "oidc_id", IsNullable = true)]
    public string OidcId { get; init; } = string.Empty;

    /// <summary>
    ///     绑定的微信账号标识
    /// </summary>
    [SugarColumn(ColumnName = "wechat_id", IsNullable = true)]
    public string WeChatId { get; init; } = string.Empty;

    /// <summary>
    ///     绑定的 Telegram 账号标识
    /// </summary>
    [SugarColumn(ColumnName = "telegram_id", IsNullable = true)]
    public string TelegramId { get; init; } = string.Empty;

    /// <summary>
    ///     旧版面板访问令牌，仅在升级过渡期内使用
    /// </summary>
    /// <remarks>
    ///     上游已标记废弃，等 <c>infra_users.access_token</c> 列删除时一并移除。
    /// </remarks>
    [SugarColumn(ColumnName = "access_token", Length = 32, IsNullable = true)]
    public string AccessToken { get; init; } = string.Empty;

    /// <summary>
    ///     旧版面板访问令牌的签发时间，Unix 秒
    /// </summary>
    /// <remarks>
    ///     与 <see cref="AccessToken" /> 一同废弃。
    /// </remarks>
    [SugarColumn(ColumnName = "access_token_created_at", IsNullable = true)]
    public long AccessTokenCreatedAt { get; init; }

    /// <summary>
    ///     剩余额度
    /// </summary>
    [SugarColumn(ColumnName = "quota", IsNullable = true)]
    public int Quota { get; init; }

    /// <summary>
    ///     已用额度
    /// </summary>
    [SugarColumn(ColumnName = "used_quota", IsNullable = true)]
    public int UsedQuota { get; init; }

    /// <summary>
    ///     请求次数
    /// </summary>
    [SugarColumn(ColumnName = "request_count", IsNullable = true)]
    public int RequestCount { get; init; }

    /// <summary>
    ///     用户所属分组，默认 <c>default</c>
    /// </summary>
    /// <remarks>
    ///     列名 <c>group</c> 是 PostgreSQL 保留字，写 SQL 时必须加引号。
    ///     这是用户与分组的唯一关联：一个用户只属于一个分组，没有关联表。
    /// </remarks>
    [SugarColumn(ColumnName = "group", Length = 64, IsNullable = true)]
    public string Group { get; init; } = string.Empty;

    /// <summary>
    ///     邀请码
    /// </summary>
    [SugarColumn(ColumnName = "aff_code", Length = 32, IsNullable = true)]
    public string AffCode { get; init; } = string.Empty;

    /// <summary>
    ///     已邀请人数
    /// </summary>
    [SugarColumn(ColumnName = "aff_count", IsNullable = true)]
    public int AffCount { get; init; }

    /// <summary>
    ///     邀请返还的剩余额度
    /// </summary>
    [SugarColumn(ColumnName = "aff_quota", IsNullable = true)]
    public int AffQuota { get; init; }

    /// <summary>
    ///     邀请返还的历史累计额度
    /// </summary>
    /// <remarks>
    ///     注意列名是 <c>aff_history</c>，与属性名不同，以 Go 的 column 标签为准。
    /// </remarks>
    [SugarColumn(ColumnName = "aff_history", IsNullable = true)]
    public int AffHistoryQuota { get; init; }

    /// <summary>
    ///     邀请人的用户 id
    /// </summary>
    [SugarColumn(ColumnName = "inviter_id", IsNullable = true)]
    public int InviterId { get; init; }

    /// <summary>
    ///     绑定的 Linux.do 账号标识
    /// </summary>
    [SugarColumn(ColumnName = "linux_do_id", IsNullable = true)]
    public string LinuxDOId { get; init; } = string.Empty;

    /// <summary>
    ///     用户设置，JSON 文本
    /// </summary>
    [SugarColumn(ColumnName = "setting", ColumnDataType = "text", IsNullable = true)]
    public string Setting { get; init; } = string.Empty;

    /// <summary>
    ///     管理员备注
    /// </summary>
    [SugarColumn(ColumnName = "remark", Length = 255, IsNullable = true)]
    public string Remark { get; init; } = string.Empty;

    /// <summary>
    ///     支付平台的客户标识
    /// </summary>
    [SugarColumn(ColumnName = "stripe_customer", Length = 64, IsNullable = true)]
    public string StripeCustomer { get; init; } = string.Empty;

    /// <summary>
    ///     创建时间，Unix 秒
    /// </summary>
    [SugarColumn(ColumnName = "created_at", IsNullable = true)]
    public long CreatedAt { get; init; }

    /// <summary>
    ///     最后登录时间，Unix 秒
    /// </summary>
    [SugarColumn(ColumnName = "last_login_at", IsNullable = true)]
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
