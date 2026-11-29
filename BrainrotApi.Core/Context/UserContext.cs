using BrainrotApi.Core.Constant;
using Microsoft.AspNetCore.Http;

namespace BrainrotApi.Core.Context;

/// <summary>
///     用户上下文，由认证过滤器在鉴权阶段填充
/// </summary>
/// <param name="httpContextAccessor">HTTP 上下文访问器</param>
public class UserContext(IHttpContextAccessor httpContextAccessor)
{
    private IDictionary<object, object?>? Items => httpContextAccessor.HttpContext?.Items;

    /// <summary>
    ///     当前用户 id，未登录时为 0
    /// </summary>
    public int Id => Items?["UserId"] as int? ?? 0;

    /// <summary>
    ///     当前登录用户名，未登录时为空串
    /// </summary>
    public string Username => Items?["Username"] as string ?? string.Empty;

    /// <summary>
    ///     角色等级，取值见 <see cref="Roles" />
    /// </summary>
    public int Role => Items?["Role"] as int? ?? Roles.Guest;

    /// <summary>
    ///     权威角色绑定 id
    /// </summary>
    public int RoleId => Items?["RoleId"] as int? ?? 0;

    /// <summary>
    ///     当前会话标识，未登录时为空串
    /// </summary>
    public string SessionId => Items?["SessionId"] as string ?? string.Empty;

    /// <summary>
    ///     原始 Authorization 头内容
    /// </summary>
    public string Token => Items?["Token"] as string ?? string.Empty;

    /// <summary>
    ///     是否管理员及以上
    /// </summary>
    public bool IsAdmin => Role >= Roles.Admin;

    /// <summary>
    ///     是否超级管理员
    /// </summary>
    public bool IsSuperuser => Role >= Roles.Root;
}
