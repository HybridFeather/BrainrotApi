using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace BrainrotApi.Console.Object.DataTransfer.Account;

/// <summary>
/// 账户资料响应，只带账户设置页要展示的字段
/// </summary>
public record AccountInfoResponse
{
    /// <summary>
    /// 登录用户名，创建后不可修改
    /// </summary>
    [JsonPropertyName("username")]
    public string Username { get; init; } = string.Empty;

    /// <summary>
    /// 昵称
    /// </summary>
    [JsonPropertyName("display_name")]
    public string DisplayName { get; init; } = string.Empty;

    /// <summary>
    /// 邮箱，登录凭据，不开放修改
    /// </summary>
    [JsonPropertyName("email")]
    public string Email { get; init; } = string.Empty;
}

/// <summary>
/// 重命名请求
/// </summary>
public record RenameRequest
{
    /// <summary>
    /// 新昵称
    /// </summary>
    [Required(ErrorMessage = "请输入昵称")]
    [StringLength(64, ErrorMessage = "昵称不能超过 64 个字符")]
    [JsonPropertyName("display_name")]
    public string DisplayName { get; init; } = string.Empty;
}

/// <summary>
/// 修改密码请求
/// </summary>
public record ModifyPasswordRequest
{
    /// <summary>
    /// 旧密码，用于确认身份
    /// </summary>
    [Required(ErrorMessage = "请输入旧密码")]
    [JsonPropertyName("current_password")]
    public string CurrentPassword { get; init; } = string.Empty;

    /// <summary>
    /// 新密码
    /// </summary>
    [Required(ErrorMessage = "请输入新密码")]
    [MinLength(8, ErrorMessage = "新密码至少 8 位")]
    [JsonPropertyName("new_password")]
    public string NewPassword { get; init; } = string.Empty;
}
