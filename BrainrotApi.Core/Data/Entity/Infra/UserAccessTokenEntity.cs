using SqlSugar;

namespace BrainrotApi.Core.Data.Entity.Infra;

/// <summary>
///     控制台个人访问令牌表，只保存令牌明文的指纹，不保存明文本身
/// </summary>
/// <remarks>
///     对应 new-api: model/user_access_token.go 的 <c>UserAccessToken</c>。
///     指纹同时充当审计记录里的 token_ref；令牌的授权范围以 JSON 文本存放在 <c>scopes</c> 列。
/// </remarks>
[SugarTable("infra_user_access_tokens")]
public class UserAccessTokenEntity
{
    /// <summary>
    ///     主键
    /// </summary>
    [SugarColumn(ColumnName = "id", IsPrimaryKey = true, IsIdentity = true)]
    public int Id { get; init; }

    /// <summary>
    ///     令牌所属用户
    /// </summary>
    [SugarColumn(ColumnName = "user_id", IsNullable = false)]
    public int UserId { get; init; }

    /// <summary>
    ///     用户给令牌起的名字，用于在令牌列表里区分用途
    /// </summary>
    [SugarColumn(ColumnName = "name", Length = 64, IsNullable = false)]
    public string Name { get; init; } = string.Empty;

    /// <summary>
    ///     令牌明文的 SHA-256 指纹，全局唯一；鉴权时用指纹反查令牌记录
    /// </summary>
    [SugarColumn(ColumnName = "token_hash", Length = 64, IsNullable = false)]
    public string TokenHash { get; init; } = string.Empty;

    /// <summary>
    ///     令牌末四位，只用于列表回显，让用户能认出自己是哪一条
    /// </summary>
    [SugarColumn(ColumnName = "token_hint", Length = 8, IsNullable = false)]
    public string TokenHint { get; init; } = string.Empty;

    /// <summary>
    ///     授权范围列表的 JSON 文本，格式不合法时按不授予任何权限处理
    /// </summary>
    [SugarColumn(ColumnName = "scopes", Length = 2048, IsNullable = false)]
    public string Scopes { get; init; } = string.Empty;

    /// <summary>
    ///     绝对过期时间，Unix 秒，0 表示永不过期
    /// </summary>
    [SugarColumn(ColumnName = "expires_at", IsNullable = false)]
    public long ExpiresAt { get; init; }

    /// <summary>
    ///     最近一次使用时间，Unix 秒，按固定间隔节流更新以免每次请求都写库
    /// </summary>
    [SugarColumn(ColumnName = "last_used_at", IsNullable = false)]
    public long LastUsedAt { get; init; }

    /// <summary>
    ///     最近一次使用时的来源 IP，入库前截断到 64 字符
    /// </summary>
    [SugarColumn(ColumnName = "last_used_ip", Length = 64, IsNullable = false)]
    public string LastUsedIp { get; init; } = string.Empty;

    /// <summary>
    ///     创建时间，Unix 秒
    /// </summary>
    [SugarColumn(ColumnName = "created_at", IsNullable = false)]
    public long CreatedAt { get; init; }
}
