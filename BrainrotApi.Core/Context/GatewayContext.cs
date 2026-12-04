using Microsoft.AspNetCore.Http;

namespace BrainrotApi.Core.Context;

/// <summary>
/// 转发面的请求上下文，由网关的令牌鉴权过滤器填充
/// </summary>
public class GatewayContext(IHttpContextAccessor httpContextAccessor)
{
    private IDictionary<object, object?>? Items => httpContextAccessor.HttpContext?.Items;

    /// <summary>
    /// 令牌主键，未鉴权时为 0
    /// </summary>
    public int TokenId => Items?["TokenId"] as int? ?? 0;

    /// <summary>
    /// 令牌所属用户 id，未鉴权时为 0
    /// </summary>
    public int UserId => Items?["UserId"] as int? ?? 0;

    /// <summary>
    /// 令牌所属用户名，未鉴权时为空串
    /// </summary>
    public string Username => Items?["Username"] as string ?? string.Empty;

    /// <summary>
    /// 本次请求使用的令牌密钥
    /// </summary>
    public string TokenKey => Items?["TokenKey"] as string ?? string.Empty;

    /// <summary>
    /// 本次请求生效的分组：令牌分组非空时覆盖用户分组
    /// </summary>
    public string UsingGroup => Items?["UsingGroup"] as string ?? string.Empty;
}
