using SqlSugar;

namespace BrainrotApi.Core.Data.Entity.Infra;

/// <summary>
///     自定义 OAuth 提供方配置表，管理员在这里登记任意 OIDC/OAuth2 提供方
/// </summary>
/// <remarks>
///     对应 new-api: model/custom_oauth_provider.go 的 <c>CustomOAuthProvider</c>。
///     <c>client_secret</c> 不回显给前端；字段映射与访问策略都以字符串形式配置，
///     前者是 gjson 路径，后者是 JSON 策略文本。启用状态没有周期性重载，改动靠同步主题广播。
/// </remarks>
[SugarTable("infra_custom_oauth_providers")]
public class CustomOAuthProviderEntity
{
    /// <summary>
    ///     主键
    /// </summary>
    [SugarColumn(ColumnName = "id", IsPrimaryKey = true, IsIdentity = true)]
    public int Id { get; init; }

    /// <summary>
    ///     展示名称，例如 GitHub Enterprise
    /// </summary>
    [SugarColumn(ColumnName = "name", Length = 64, IsNullable = false)]
    public string Name { get; init; } = string.Empty;

    /// <summary>
    ///     URL 里用的标识，全局唯一；只能是小写字母、数字与连字符，telegram 被内置实现占用
    /// </summary>
    [SugarColumn(ColumnName = "slug", Length = 64, IsNullable = false)]
    public string Slug { get; init; } = string.Empty;

    /// <summary>
    ///     图标名，取图标库里的标识
    /// </summary>
    [SugarColumn(ColumnName = "icon", Length = 128, IsNullable = false)]
    public string Icon { get; init; } = string.Empty;

    /// <summary>
    ///     是否启用，未启用的提供方不出现在登录选项里
    /// </summary>
    [SugarColumn(ColumnName = "enabled", IsNullable = false)]
    public bool Enabled { get; init; }

    /// <summary>
    ///     OAuth 客户端 ID
    /// </summary>
    [SugarColumn(ColumnName = "client_id", Length = 256, IsNullable = false)]
    public string ClientId { get; init; } = string.Empty;

    /// <summary>
    ///     OAuth 客户端密钥，不返回给前端
    /// </summary>
    [SugarColumn(ColumnName = "client_secret", Length = 512, IsNullable = false)]
    public string ClientSecret { get; init; } = string.Empty;

    /// <summary>
    ///     授权端点地址，浏览器会跳转到这里
    /// </summary>
    [SugarColumn(ColumnName = "authorization_endpoint", Length = 512, IsNullable = false)]
    public string AuthorizationEndpoint { get; init; } = string.Empty;

    /// <summary>
    ///     换取令牌的端点地址
    /// </summary>
    [SugarColumn(ColumnName = "token_endpoint", Length = 512, IsNullable = false)]
    public string TokenEndpoint { get; init; } = string.Empty;

    /// <summary>
    ///     拉取用户信息的端点地址
    /// </summary>
    [SugarColumn(ColumnName = "user_info_endpoint", Length = 512, IsNullable = false)]
    public string UserInfoEndpoint { get; init; } = string.Empty;

    /// <summary>
    ///     请求的授权范围，空格分隔
    /// </summary>
    [SugarColumn(ColumnName = "scopes", Length = 256, IsNullable = false)]
    public string Scopes { get; init; } = string.Empty;

    /// <summary>
    ///     用户信息里取用户 ID 的字段路径，默认 sub
    /// </summary>
    [SugarColumn(ColumnName = "user_id_field", Length = 128, IsNullable = false)]
    public string UserIdField { get; init; } = string.Empty;

    /// <summary>
    ///     用户信息里取用户名的字段路径，默认 preferred_username
    /// </summary>
    [SugarColumn(ColumnName = "username_field", Length = 128, IsNullable = false)]
    public string UsernameField { get; init; } = string.Empty;

    /// <summary>
    ///     用户信息里取显示名的字段路径，默认 name
    /// </summary>
    [SugarColumn(ColumnName = "display_name_field", Length = 128, IsNullable = false)]
    public string DisplayNameField { get; init; } = string.Empty;

    /// <summary>
    ///     用户信息里取邮箱的字段路径，默认 email
    /// </summary>
    [SugarColumn(ColumnName = "email_field", Length = 128, IsNullable = false)]
    public string EmailField { get; init; } = string.Empty;

    /// <summary>
    ///     OIDC 发现端点，留空表示按固定端点配置走纯 OAuth2
    /// </summary>
    [SugarColumn(ColumnName = "well_known", Length = 512, IsNullable = false)]
    public string WellKnown { get; init; } = string.Empty;

    /// <summary>
    ///     客户端认证方式，0 自动、1 参数传递、2 Basic 头
    /// </summary>
    [SugarColumn(ColumnName = "auth_style", IsNullable = false)]
    public int AuthStyle { get; init; }

    /// <summary>
    ///     访问策略的 JSON 文本，按用户信息里的字段决定是否放行
    /// </summary>
    [SugarColumn(ColumnName = "access_policy", ColumnDataType = "text", IsNullable = false)]
    public string AccessPolicy { get; init; } = string.Empty;

    /// <summary>
    ///     策略拒绝登录时展示给用户的提示文案模板
    /// </summary>
    [SugarColumn(ColumnName = "access_denied_message", Length = 512, IsNullable = false)]
    public string AccessDeniedMessage { get; init; } = string.Empty;

    /// <summary>
    ///     创建时间
    /// </summary>
    [SugarColumn(ColumnName = "created_at", IsNullable = false)]
    public DateTime CreatedAt { get; init; }

    /// <summary>
    ///     更新时间
    /// </summary>
    [SugarColumn(ColumnName = "updated_at", IsNullable = false)]
    public DateTime UpdatedAt { get; init; }
}