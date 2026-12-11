using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace BrainrotApi.Console.Object.DataTransfer.Auth;

/// <summary>
/// 登录请求
/// </summary>
public record LoginRequest
{
    /// <summary>
    /// 用户名，也允许填邮箱
    /// </summary>
    [Required(ErrorMessage = "用户名不能为空")]
    [StringLength(64, ErrorMessage = "用户名长度不能超过 64 个字符")]
    [JsonPropertyName("username")]
    public string Username { get; init; } = string.Empty;

    /// <summary>
    /// 明文密码
    /// </summary>
    [Required(ErrorMessage = "密码不能为空")]
    [JsonPropertyName("password")]
    public string Password { get; init; } = string.Empty;
}

/// <summary>
/// 登录响应
/// </summary>
public record LoginResponse
{
    /// <summary>
    /// 访问令牌
    /// </summary>
    [JsonPropertyName("access_token")]
    public string AccessToken { get; init; } = string.Empty;

    /// <summary>
    /// 令牌类型，固定 Bearer
    /// </summary>
    [JsonPropertyName("token_type")]
    public string TokenType { get; init; } = "Bearer";

    /// <summary>
    /// 访问令牌过期时间，Unix 秒
    /// </summary>
    [JsonPropertyName("access_expires_at")]
    public long AccessExpiresAt { get; init; }

    /// <summary>
    /// 会话信息
    /// </summary>
    [JsonPropertyName("session")]
    public SessionResponse Session { get; init; } = new();

    /// <summary>
    /// 登录用户
    /// </summary>
    [JsonPropertyName("user")]
    public UserResponse User { get; init; } = new();

    /// <summary>
    /// 是否还需要再验一次两步验证码；为 true 时这次不发会话
    /// </summary>
    [JsonPropertyName("requires_2fa")]
    public bool Requires2Fa { get; init; }

    /// <summary>
    /// 登录流程令牌，验两步验证码时原样带回
    /// </summary>
    [JsonPropertyName("flow_token")]
    public string FlowToken { get; init; } = string.Empty;

    /// <summary>
    /// 登录流程过期时间，Unix 秒
    /// </summary>
    [JsonPropertyName("flow_expires_at")]
    public long FlowExpiresAt { get; init; }
}

/// <summary>
/// 两步验证码提交
/// </summary>
public record TwoFactorVerifyRequest
{
    /// <summary>
    /// 登录时拿到的流程令牌
    /// </summary>
    [Required(ErrorMessage = "登录流程令牌不能为空")]
    [JsonPropertyName("flow_token")]
    public string FlowToken { get; init; } = string.Empty;

    /// <summary>
    /// 用户输入的 6 位验证码
    /// </summary>
    [Required(ErrorMessage = "验证码不能为空")]
    [StringLength(6, MinimumLength = 6, ErrorMessage = "验证码必须是 6 位")]
    [JsonPropertyName("code")]
    public string Code { get; init; } = string.Empty;
}

/// <summary>
/// 退出登录的响应
/// </summary>
public record LogoutResponse
{
    /// <summary>
    /// 被吊销的会话标识，没有可吊销的会话时为空串
    /// </summary>
    [JsonPropertyName("revoked_sid")]
    public string RevokedSid { get; init; } = string.Empty;

    /// <summary>
    /// 是否已清空刷新令牌 cookie
    /// </summary>
    [JsonPropertyName("cookie_cleared")]
    public bool CookieCleared { get; init; }
}

/// <summary>
/// 会话信息，随登录响应下发
/// </summary>
public record SessionResponse
{
    /// <summary>
    /// 会话标识
    /// </summary>
    [JsonPropertyName("sid")]
    public string Sid { get; init; } = string.Empty;

    /// <summary>
    /// 是否是当前请求所在的会话
    /// </summary>
    [JsonPropertyName("current")]
    public bool Current { get; init; } = true;

    /// <summary>
    /// 登录方式
    /// </summary>
    [JsonPropertyName("login_method")]
    public string LoginMethod { get; init; } = string.Empty;

    /// <summary>
    /// 登录来源 IP
    /// </summary>
    [JsonPropertyName("ip")]
    public string Ip { get; init; } = string.Empty;

    /// <summary>
    /// 登录来源 User-Agent
    /// </summary>
    [JsonPropertyName("user_agent")]
    public string UserAgent { get; init; } = string.Empty;

    /// <summary>
    /// 创建时间，Unix 秒
    /// </summary>
    [JsonPropertyName("created_at")]
    public long CreatedAt { get; init; }

    /// <summary>
    /// 最后活跃时间，Unix 秒
    /// </summary>
    [JsonPropertyName("last_active_at")]
    public long LastActiveAt { get; init; }

    /// <summary>
    /// 过期时间，Unix 秒
    /// </summary>
    [JsonPropertyName("expires_at")]
    public long ExpiresAt { get; init; }
}

/// <summary>
/// 登录用户的基本信息
/// </summary>
public record UserResponse
{
    /// <summary>
    /// 用户 id
    /// </summary>
    [JsonPropertyName("id")]
    public int Id { get; init; }

    /// <summary>
    /// 用户名
    /// </summary>
    [JsonPropertyName("username")]
    public string Username { get; init; } = string.Empty;

    /// <summary>
    /// 显示名
    /// </summary>
    [JsonPropertyName("display_name")]
    public string DisplayName { get; init; } = string.Empty;

    /// <summary>
    /// 权威角色绑定 id
    /// </summary>
    [JsonPropertyName("role_id")]
    public int RoleId { get; init; }

    /// <summary>
    /// 用户状态
    /// </summary>
    [JsonPropertyName("status")]
    public int Status { get; init; }

    /// <summary>
    /// 邮箱
    /// </summary>
    [JsonPropertyName("email")]
    public string Email { get; init; } = string.Empty;

    /// <summary>
    /// 剩余额度
    /// </summary>
    [JsonPropertyName("quota")]
    public int Quota { get; init; }

    /// <summary>
    /// 已用额度
    /// </summary>
    [JsonPropertyName("used_quota")]
    public int UsedQuota { get; init; }

    /// <summary>
    /// 请求次数
    /// </summary>
    [JsonPropertyName("request_count")]
    public int RequestCount { get; init; }

    /// <summary>
    /// 用户设置，JSON 文本
    /// </summary>
    [JsonPropertyName("setting")]
    public string Setting { get; init; } = string.Empty;
}
