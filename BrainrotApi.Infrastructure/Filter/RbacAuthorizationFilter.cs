using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Logging;

namespace BrainrotApi.Infrastructure.Filter;

/// <summary>
///     基于路由的接口权限过滤器
/// </summary>
/// <remarks>
///     对应 new-api: middleware/permission.go 的 <c>RequireRoutePermission</c>。
///     它依赖认证过滤器先写入的用户标识，因此必须与 <see cref="UserAuthFilter" /> 等成对挂载，
///     并且 <see cref="Order" /> 要大于认证过滤器的值。
/// </remarks>
/// <param name="logger">日志器</param>
public class RbacAuthorizationFilter(ILogger<RbacAuthorizationFilter> logger)
    : IAsyncAuthorizationFilter, IOrderedFilter
{
    /// <summary>
    ///     保证在认证过滤器之后执行
    /// </summary>
    public int Order => -900;

    /// <summary>
    ///     执行接口权限判定
    /// </summary>
    /// <param name="context">授权上下文</param>
    public Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        var userId = context.HttpContext.Items["UserId"] as int? ?? 0;
        if (userId <= 0)
        {
            // 只挂了接口权限过滤器、没挂认证过滤器：拿不到用户，必须拒绝
            logger.LogWarning("未经过认证就进入接口权限判定：{Path}", context.HttpContext.Request.Path);
            context.Result = new UnauthorizedObjectResult("Unauthorized");
            return Task.CompletedTask;
        }

        // 接口权限模型尚未接入（new-api 用 menus 表按路由判定，且启动时校验路由与菜单一一对应）；
        // 未实现的校验必须显式失败，不能静默放行
        throw new NotSupportedException("接口权限校验尚未实现：menus 表与路由映射待接入。");
    }
}
