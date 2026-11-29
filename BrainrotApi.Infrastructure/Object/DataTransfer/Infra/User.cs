using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace BrainrotApi.Infrastructure.Object.DataTransfer.Infra;

/// <summary>
///     登录请求
/// </summary>
/// <remarks>
///     对应 new-api: controller/user.go 的 <c>LoginRequest</c>。
///     其中 <c>password_encrypted</c> / <c>encryption_key_id</c> 两个字段对应的密码加密登录未实现，
///     这里只接受明文密码。
///     校验特性由 <c>InvalidModelStateResponseFactory</c> 接管，失败时返回
///     <c>{ success: false, message: "..." }</c> 与 HTTP 400。
/// </remarks>
public record LoginRequest
{
    /// <summary>
    ///     用户名，也允许填邮箱
    /// </summary>
    [Required(ErrorMessage = "用户名不能为空")]
    [StringLength(64, ErrorMessage = "用户名长度不能超过 64 个字符")]
    [JsonPropertyName("username")]
    public string Username { get; init; } = string.Empty;

    /// <summary>
    ///     明文密码
    /// </summary>
    [Required(ErrorMessage = "密码不能为空")]
    [JsonPropertyName("password")]
    public string Password { get; init; } = string.Empty;
}

/// <summary>
///     登录响应
/// </summary>
/// <remarks>
///     对应 new-api: controller/user.go 的 <c>writeLoginResponse</c> 里的 <c>data</c> 体。
/// </remarks>
public record LoginResponse
{
    /// <summary>
    ///     访问令牌
    /// </summary>
    [JsonPropertyName("access_token")]
    public string AccessToken { get; init; } = string.Empty;

    /// <summary>
    ///     令牌类型，固定 Bearer
    /// </summary>
    [JsonPropertyName("token_type")]
    public string TokenType { get; init; } = "Bearer";

    /// <summary>
    ///     访问令牌过期时间，Unix 秒
    /// </summary>
    [JsonPropertyName("access_expires_at")]
    public long AccessExpiresAt { get; init; }

    /// <summary>
    ///     会话信息
    /// </summary>
    [JsonPropertyName("session")]
    public SessionResponse Session { get; init; } = new();

    /// <summary>
    ///     登录用户
    /// </summary>
    [JsonPropertyName("user")]
    public UserResponse User { get; init; } = new();
}

/// <summary>
///     会话信息，随登录响应下发
/// </summary>
public record SessionResponse
{
    /// <summary>
    ///     会话标识
    /// </summary>
    [JsonPropertyName("sid")]
    public string Sid { get; init; } = string.Empty;

    /// <summary>
    ///     是否是当前请求所在的会话
    /// </summary>
    [JsonPropertyName("current")]
    public bool Current { get; init; } = true;

    /// <summary>
    ///     登录方式
    /// </summary>
    [JsonPropertyName("login_method")]
    public string LoginMethod { get; init; } = string.Empty;

    /// <summary>
    ///     登录来源 IP
    /// </summary>
    [JsonPropertyName("ip")]
    public string Ip { get; init; } = string.Empty;

    /// <summary>
    ///     登录来源 User-Agent
    /// </summary>
    [JsonPropertyName("user_agent")]
    public string UserAgent { get; init; } = string.Empty;

    /// <summary>
    ///     创建时间，Unix 秒
    /// </summary>
    [JsonPropertyName("created_at")]
    public long CreatedAt { get; init; }

    /// <summary>
    ///     最后活跃时间，Unix 秒
    /// </summary>
    [JsonPropertyName("last_active_at")]
    public long LastActiveAt { get; init; }

    /// <summary>
    ///     过期时间，Unix 秒
    /// </summary>
    [JsonPropertyName("expires_at")]
    public long ExpiresAt { get; init; }
}

/// <summary>
///     登录用户的基本信息
/// </summary>
/// <remarks>
///     对应 new-api: controller/user.go 的 <c>buildSelfUserData</c>，只取已映射的字段。
///     暂未包含 <c>permissions</c> / <c>sidebar_modules</c>：菜单与角色表尚未接入。
/// </remarks>
public record UserResponse
{
    /// <summary>
    ///     用户 id
    /// </summary>
    [JsonPropertyName("id")]
    public int Id { get; init; }

    /// <summary>
    ///     用户名
    /// </summary>
    [JsonPropertyName("username")]
    public string Username { get; init; } = string.Empty;

    /// <summary>
    ///     显示名
    /// </summary>
    [JsonPropertyName("display_name")]
    public string DisplayName { get; init; } = string.Empty;

    /// <summary>
    ///     旧版等级值
    /// </summary>
    [JsonPropertyName("role")]
    public int Role { get; init; }

    /// <summary>
    ///     权威角色绑定 id
    /// </summary>
    [JsonPropertyName("role_id")]
    public int RoleId { get; init; }

    /// <summary>
    ///     用户状态
    /// </summary>
    [JsonPropertyName("status")]
    public int Status { get; init; }

    /// <summary>
    ///     邮箱
    /// </summary>
    [JsonPropertyName("email")]
    public string Email { get; init; } = string.Empty;

    /// <summary>
    ///     剩余额度
    /// </summary>
    [JsonPropertyName("quota")]
    public int Quota { get; init; }

    /// <summary>
    ///     已用额度
    /// </summary>
    [JsonPropertyName("used_quota")]
    public int UsedQuota { get; init; }

    /// <summary>
    ///     请求次数
    /// </summary>
    [JsonPropertyName("request_count")]
    public int RequestCount { get; init; }

    /// <summary>
    ///     用户设置，JSON 文本
    /// </summary>
    [JsonPropertyName("setting")]
    public string Setting { get; init; } = string.Empty;
}
