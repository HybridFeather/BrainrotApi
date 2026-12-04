namespace BrainrotApi.Core.Object.Business;

/// <summary>
/// 经过服务端校验的身份，挂在每个管理面请求上
/// </summary>
public record AuthIdentity(int UserId, string SessionId, long UserAuthVersion, long SessionVersion);

/// <summary>
/// 会话信息，随登录结果一起返回给前端
/// </summary>
public record LoginSessionView(
    string Sid,
    string LoginMethod,
    string Ip,
    string UserAgent,
    long CreatedAt,
    long LastActiveAt,
    long ExpiresAt);

/// <summary>
/// 一次登录的完整凭据
/// </summary>
public record AuthBundle(
    string AccessToken,
    string TokenType,
    long AccessExpiresAt,
    LoginSessionView Session,
    string RefreshToken);