using SqlSugar;

namespace BrainrotApi.Core.Data.Entity.Infra;

/// <summary>
///     认证流程状态表，寄存登录、绑定、注册这类一次性动作的短时状态
/// </summary>
/// <remarks>
///     对应 new-api: model/auth_flow.go 的 <c>AuthFlow</c>。
///     库里只存流程令牌的 HMAC，原文不落库；<c>token_hash</c> 上的唯一索引同时用来原子地拒绝重放。
/// </remarks>
[SugarTable("infra_auth_flows")]
public class AuthFlowEntity
{
    /// <summary>
    ///     主键
    /// </summary>
    [SugarColumn(ColumnName = "id", IsPrimaryKey = true, IsIdentity = true)]
    public long Id { get; init; }

    /// <summary>
    ///     流程令牌的 HMAC 值，唯一；明文令牌只下发给发起方，库里查不到原文
    /// </summary>
    [SugarColumn(ColumnName = "token_hash", Length = 64, IsNullable = false)]
    public string TokenHash { get; init; } = string.Empty;

    /// <summary>
    ///     流程用途，例如 oauth、2fa_login、passkey_register，令牌不能跨用途使用
    /// </summary>
    [SugarColumn(ColumnName = "purpose", Length = 32, IsNullable = false)]
    public string Purpose { get; init; } = string.Empty;

    /// <summary>
    ///     流程绑定的外部提供方标识，为空表示不限定提供方
    /// </summary>
    [SugarColumn(ColumnName = "provider", Length = 64, IsNullable = false)]
    public string Provider { get; init; } = string.Empty;

    /// <summary>
    ///     流程意图，取 login、bind、verify 之一，决定消费后走哪条分支
    /// </summary>
    [SugarColumn(ColumnName = "intent", Length = 16, IsNullable = false)]
    public string Intent { get; init; } = string.Empty;

    /// <summary>
    ///     流程绑定的用户，未绑定到具体用户时为 0
    /// </summary>
    [SugarColumn(ColumnName = "user_id", IsNullable = false)]
    public int UserId { get; init; }

    /// <summary>
    ///     发起流程的会话标识，用于把一次性动作锁死在原会话上
    /// </summary>
    [SugarColumn(ColumnName = "session_id", Length = 64, IsNullable = false)]
    public string SessionId { get; init; } = string.Empty;

    /// <summary>
    ///     流程自带的 JSON 载荷，由消费方解析后决定后续动作
    /// </summary>
    [SugarColumn(ColumnName = "payload", ColumnDataType = "text", IsNullable = false)]
    public string Payload { get; init; } = string.Empty;

    /// <summary>
    ///     创建时间
    /// </summary>
    [SugarColumn(ColumnName = "created_at", IsNullable = false)]
    public DateTime CreatedAt { get; init; }

    /// <summary>
    ///     过期时间，已过期的流程既不能被读取也不能被消费
    /// </summary>
    [SugarColumn(ColumnName = "expires_at", IsNullable = false)]
    public DateTime ExpiresAt { get; init; }

    /// <summary>
    ///     被消费的时间，非空即表示这条流程已经用掉
    /// </summary>
    [SugarColumn(ColumnName = "consumed_at", IsNullable = true)]
    public DateTime? ConsumedAt { get; init; }
}