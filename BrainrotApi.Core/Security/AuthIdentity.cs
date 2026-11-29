namespace BrainrotApi.Core.Security;

/// <summary>
///     经过服务端校验的身份，挂在每个管理面请求上
/// </summary>
/// <remarks>
///     对应 new-api: model 的 <c>AuthSessionIdentity</c>。
///     角色、状态、分组不放进令牌，每次都从数据库/缓存取，令牌只证明"这是哪个会话"。
/// </remarks>
/// <param name="UserId">用户 id，来自 JWT 的 sub</param>
/// <param name="SessionId">会话标识，来自 JWT 的 sid</param>
/// <param name="UserAuthVersion">签发时的用户认证版本，来自 JWT 的 uv</param>
/// <param name="SessionVersion">签发时的会话版本，来自 JWT 的 sv</param>
public record AuthIdentity(int UserId, string SessionId, long UserAuthVersion, long SessionVersion);

/// <summary>
///     会话信息，随登录结果一起返回给前端
/// </summary>
/// <param name="Sid">会话标识</param>
/// <param name="LoginMethod">登录方式</param>
/// <param name="Ip">登录来源 IP</param>
/// <param name="UserAgent">登录来源 User-Agent</param>
/// <param name="CreatedAt">创建时间，Unix 秒</param>
/// <param name="LastActiveAt">最后活跃时间，Unix 秒</param>
/// <param name="ExpiresAt">过期时间，Unix 秒</param>
public record LoginSessionView(
    string Sid,
    string LoginMethod,
    string Ip,
    string UserAgent,
    long CreatedAt,
    long LastActiveAt,
    long ExpiresAt);

/// <summary>
///     一次登录的完整凭据
/// </summary>
/// <param name="AccessToken">放进 Authorization 头的 JWT</param>
/// <param name="TokenType">令牌类型，固定 Bearer</param>
/// <param name="AccessExpiresAt">访问令牌过期时间，Unix 秒</param>
/// <param name="Session">会话信息</param>
/// <param name="RefreshToken">刷新令牌原文，只下发一次</param>
public record AuthBundle(
    string AccessToken,
    string TokenType,
    long AccessExpiresAt,
    LoginSessionView Session,
    string RefreshToken);
