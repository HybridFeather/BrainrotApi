using BrainrotApi.Core.Data.Entity.Infra;
using BrainrotApi.Core.Security;
using BrainrotApi.Infrastructure.Service.Infra;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Logging;

namespace BrainrotApi.Infrastructure.Filter;

/// <summary>
///     管理面认证过滤器
/// </summary>
/// <remarks>
///     对应 new-api: middleware/auth.go 的 <c>authHelper</c>。
///     只负责"认出是谁"：解析令牌 → 校验会话 → 用户状态 → 写入上下文。
///     **不做任何授权判定**——"能不能访问这个接口"由 <see cref="RbacAuthorizationFilter" /> 承担。
/// </remarks>
/// <param name="logger">日志器</param>
/// <param name="jwtService">令牌解析</param>
/// <param name="authSessionService">会话校验</param>
public class AuthenticateFilter(
    ILogger<AuthenticateFilter> logger,
    JwtService jwtService,
    AuthSessionService authSessionService)
    : IAsyncAuthorizationFilter, IOrderedFilter
{
    /// <summary>
    ///     保证在权限过滤器之前执行
    /// </summary>
    public int Order => -1000;

    /// <summary>
    ///     执行认证
    /// </summary>
    /// <param name="context">授权上下文</param>
    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        var path = context.HttpContext.Request.Path;
        var raw = ExtractBearerToken(context.HttpContext.Request.Headers.Authorization.ToString());

        if (string.IsNullOrEmpty(raw))
        {
            context.Result = new UnauthorizedObjectResult("Unauthorized");
            return;
        }

        var (identity, isInternal, parseError) = jwtService.ParseDashboardAccessToken(raw);
        if (!isInternal)
        {
            // 个人访问令牌（PAT）分支尚未接入，非本系统令牌一律拒绝
            logger.LogDebug("非管理面令牌，拒绝：{Path}", path);
            context.Result = new UnauthorizedObjectResult("Unauthorized");
            return;
        }

        if (identity == null)
        {
            logger.LogDebug("令牌校验失败：{Path}，原因 {Reason}", path, parseError);
            context.Result = new UnauthorizedObjectResult("Unauthorized");
            return;
        }

        UserSessionEntity session;
        UserEntity user;
        try
        {
            (session, user) = await authSessionService.ValidateLoginSessionAsync(identity);
        }
        catch (AuthException exception)
        {
            logger.LogInformation("会话校验未通过：用户 {UserId} 路径 {Path}，原因 {Reason}",
                identity.UserId, path, exception.Message);
            context.Result = new UnauthorizedObjectResult(exception.Message);
            return;
        }

        if (string.IsNullOrWhiteSpace(user.Username) || user.Id <= 0)
        {
            context.Result = new UnauthorizedObjectResult("Unauthorized, invalid user info");
            return;
        }

        var items = context.HttpContext.Items;
        items["UserId"] = user.Id;
        items["Username"] = user.Username;
        items["Role"] = LegacyRoleOf(user);
        items["RoleId"] = user.RoleId;
        items["SessionId"] = session.Sid;
        items["Token"] = raw;

        logger.LogDebug("认证通过：用户 {UserId} 会话 {Sid} 路径 {Path}", user.Id, session.Sid, path);
    }

    /// <summary>
    ///     把权威角色映射回旧的等级值，供仍在读等级的历史代码使用
    /// </summary>
    /// <remarks>
    ///     对应 new-api: middleware/auth.go 的 <c>effectiveLegacyRole</c>。
    ///     这是过渡垫片，不是授权依据：角色表尚未映射，先直接读 <c>users.role</c>；
    ///     <c>roles</c> 表落地后改为按 role_id 推导。
    /// </remarks>
    /// <param name="user">用户实体</param>
    /// <returns>角色等级</returns>
    private static int LegacyRoleOf(UserEntity user) => user.Role;

    private static string ExtractBearerToken(string header)
    {
        header = header.Trim();
        if (header.Length == 0) return string.Empty;

        var parts = header.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length == 2 && parts[0].Equals("Bearer", StringComparison.OrdinalIgnoreCase)) return parts[1];

        return parts.Length == 1 ? parts[0] : string.Empty;
    }
}
