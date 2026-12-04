using BrainrotApi.Console.Service;
using BrainrotApi.Console.Service.Infra;
using BrainrotApi.Core.Data.Entity.Infra;
using BrainrotApi.Core.Security;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace BrainrotApi.Console.Filter;

/// <summary>
/// 用户鉴权
/// </summary>
public class AuthenticateFilter(
    ILogger<AuthenticateFilter> logger,
    JwtService jwtService,
    AuthService authSessionService)
    : IAsyncAuthorizationFilter
{
    /// <summary>
    /// 执行认证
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
        items["RoleId"] = user.RoleId;
        items["SessionId"] = session.Sid;
        items["Token"] = raw;

        logger.LogDebug("认证通过：用户 {UserId} 会话 {Sid} 路径 {Path}", user.Id, session.Sid, path);
    }

    
    /// <summary>
    /// 从Header中获取token
    /// </summary>
    /// <param name="header"></param>
    /// <returns></returns>
    private string ExtractBearerToken(string header)
    {
        header = header.Trim();
        if (header.Length == 0) return string.Empty;

        var parts = header.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length == 2 && parts[0].Equals("Bearer", StringComparison.OrdinalIgnoreCase)) return parts[1];

        return parts.Length == 1 ? parts[0] : string.Empty;
    }
}