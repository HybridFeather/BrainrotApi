using BrainrotApi.Core.Constant;
using SqlSugar;

namespace BrainrotApi.Core.Data.Entity.Infra;

/// <summary>
///     登录会话表
/// </summary>
/// <remarks>
///     对应 new-api: model/user_session.go 的 <c>UserSession</c>。
///     登录态的权威来源就是这张表；JWT 只是把 <c>Sid</c> 与两个版本号带到服务端的载体。
/// </remarks>
[SugarTable("infra_user_sessions")]
public class UserSessionEntity
{
    /// <summary>
    ///     会话标识，随机 UUID，同时也是 JWT 里的 sid 声明
    /// </summary>
    [SugarColumn(ColumnName = "sid", Length = 64, IsPrimaryKey = true)]
    public string Sid { get; init; } = string.Empty;

    /// <summary>
    ///     所属用户
    /// </summary>
    [SugarColumn(ColumnName = "user_id", IsNullable = false)]
    public int UserId { get; init; }

    /// <summary>
    ///     会话版本，吊销/轮换时自增
    /// </summary>
    [SugarColumn(ColumnName = "version", IsNullable = false)]
    public long Version { get; init; } = 1;

    /// <summary>
    ///     签发时的用户认证版本，与 users.auth_version 比对
    /// </summary>
    [SugarColumn(ColumnName = "user_auth_version", IsNullable = false)]
    public long UserAuthVersion { get; init; }

    /// <summary>
    ///     会话状态
    /// </summary>
    [SugarColumn(ColumnName = "status", Length = 16, IsNullable = false)]
    public string Status { get; init; } = UserSessionStatus.Active;

    /// <summary>
    ///     刷新令牌的哈希，原文只下发一次
    /// </summary>
    [SugarColumn(ColumnName = "refresh_hash", Length = 64, IsNullable = false)]
    public string RefreshHash { get; init; } = string.Empty;

    /// <summary>
    ///     轮换前的刷新令牌哈希，用于容忍并发刷新
    /// </summary>
    [SugarColumn(ColumnName = "previous_refresh_hash", Length = 64, IsNullable = true)]
    public string PreviousRefreshHash { get; init; } = string.Empty;

    /// <summary>
    ///     轮换前令牌的有效截止时间
    /// </summary>
    [SugarColumn(ColumnName = "previous_valid_until", IsNullable = false)]
    public long PreviousValidUntil { get; init; }

    /// <summary>
    ///     登录方式
    /// </summary>
    [SugarColumn(ColumnName = "login_method", Length = 32, IsNullable = false)]
    public string LoginMethod { get; init; } = string.Empty;

    /// <summary>
    ///     登录来源 IP
    /// </summary>
    [SugarColumn(ColumnName = "ip", Length = 64, IsNullable = true)]
    public string Ip { get; init; } = string.Empty;

    /// <summary>
    ///     登录来源 User-Agent
    /// </summary>
    [SugarColumn(ColumnName = "user_agent", ColumnDataType = "text", IsNullable = true)]
    public string UserAgent { get; init; } = string.Empty;

    /// <summary>
    ///     创建时间，Unix 秒
    /// </summary>
    [SugarColumn(ColumnName = "created_at", IsNullable = false)]
    public long CreatedAt { get; init; }

    /// <summary>
    ///     最后活跃时间，Unix 秒
    /// </summary>
    [SugarColumn(ColumnName = "last_active_at", IsNullable = false)]
    public long LastActiveAt { get; init; }

    /// <summary>
    ///     过期时间，Unix 秒
    /// </summary>
    [SugarColumn(ColumnName = "expires_at", IsNullable = false)]
    public long ExpiresAt { get; init; }

    /// <summary>
    ///     吊销时间，0 表示未吊销
    /// </summary>
    [SugarColumn(ColumnName = "revoked_at", IsNullable = false)]
    public long RevokedAt { get; init; }

    /// <summary>
    ///     吊销原因
    /// </summary>
    [SugarColumn(ColumnName = "revoked_reason", Length = 64, IsNullable = true)]
    public string RevokedReason { get; init; } = string.Empty;
}
