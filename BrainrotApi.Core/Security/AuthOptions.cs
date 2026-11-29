namespace BrainrotApi.Core.Security;

/// <summary>
///     配置文件中的 Auth 节点
/// </summary>
public record AuthOptions
{
    /// <summary>
    ///     会话密钥，同时在 HMAC 派生后作为令牌签名密钥；无默认值，启动时校验必须存在
    /// </summary>
    public string SessionSecret { get; init; } = string.Empty;

    /// <summary>
    ///     登录会话有效期，单位分钟
    /// </summary>
    public int LoginSessionTtlMinutes { get; init; } = 10080;

    /// <summary>
    ///     同一用户同时有效的会话上限
    /// </summary>
    public int ActiveSessionLimit { get; init; } = 10;

    /// <summary>
    ///     时间窗口内允许签发的会话数上限，防刷登录
    /// </summary>
    public int IssuanceLimit { get; init; } = 10;

    /// <summary>
    ///     签发频率限制的窗口长度，单位秒
    /// </summary>
    public int IssuanceWindowSeconds { get; init; } = 3600;

    /// <summary>
    ///     会话 cookie 是否只在 HTTPS 下发送；本地开发默认关闭
    /// </summary>
    public bool SessionCookieSecure { get; init; }

    /// <summary>
    ///     已吊销会话的保留天数，过了这个窗口才会被清理任务删除
    /// </summary>
    public int UserSessionRevokedRetentionDays { get; init; } = 7;

    /// <summary>
    ///     一小时内签发会话数的告警阈值，超过只记日志，不阻断
    /// </summary>
    public int UserSessionHourlyAlertThreshold { get; init; } = 5000;

    /// <summary>
    ///     当前节点是否为主节点；只有主节点执行认证产物的定期清理
    /// </summary>
    public bool IsMasterNode { get; init; } = true;
}

/// <summary>
///     配置文件中的 Jwt 节点，只管令牌格式，不含密钥
/// </summary>
public record JwtConfig
{
    /// <summary>
    ///     签发者
    /// </summary>
    public string Issuer { get; init; } = "BrainrotApi";

    /// <summary>
    ///     受众
    /// </summary>
    public string Audience { get; init; } = "BrainrotApi";

    /// <summary>
    ///     访问令牌有效期，单位分钟
    /// </summary>
    public int ExpiryMinutes { get; init; } = 60;
}
