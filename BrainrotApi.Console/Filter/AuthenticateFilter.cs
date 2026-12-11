using BrainrotApi.Console.Context;
using BrainrotApi.Console.Service;
using BrainrotApi.Console.Service.Infra;
using BrainrotApi.Core.Data.Entity.Infra;
using BrainrotApi.Core.Security;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace BrainrotApi.Console.Filter;

/// <summary>
/// 会话令牌校验：解析 JWT、校验会话与用户状态，把当前用户写进上下文
/// </summary>
/// <remarks>
/// 只认本系统签发的会话令牌，其它凭据一律拒绝
/// </remarks>
public class AuthenticateFilter(
    ILogger<AuthenticateFilter> logger,
    JwtService jwtService,
    AuthService authSessionService,
    UserContext userContext)
    : IAsyncAuthorizationFilter
{
    /// <summary>
    /// 执行认证
    /// </summary>
    /// <param name="context">授权上下文</param>
    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        var http = context.HttpContext;
        var path = http.Request.Path;
        var raw = ExtractBearerToken(http.Request.Headers.Authorization.ToString());

        if (string.IsNullOrEmpty(raw))
        {
            context.Result = new UnauthorizedObjectResult("Unauthorized");
            return;
        }

        var (identity, isSessionToken, parseError) = jwtService.ParseAccessToken(raw);

        // 不是本系统的会话令牌，一律拒绝
        if (!isSessionToken)
        {
            logger.LogDebug("凭据不是会话令牌：{Path}", path);
            context.Result = new UnauthorizedObjectResult("Unauthorized");
            return;
        }

        // 是 JWT，但签名、有效期、issuer/audience 校验没过，或者声明缺字段
        if (identity == null)
        {
            logger.LogDebug("令牌校验失败：{Path} 原因 {Reason}", path, parseError);
            context.Result = new UnauthorizedObjectResult("Unauthorized");
            return;
        }

        UserSessionEntity session;
        UserEntity user;
        try
        {
            // 查会话表和用户表：会话被吊销、版本对不上、用户被禁用、auth_version 变了，都在这里挡住
            (session, user) = await authSessionService.ValidateLoginSessionAsync(identity);
        }
        catch (AuthException exception)
        {
            logger.LogInformation("会话校验未通过：用户 {UserId} 路径 {Path} 原因 {Reason}",
                identity.UserId, path, exception.Message);
            context.Result = new UnauthorizedObjectResult(exception.Message);
            return;
        }

        if (string.IsNullOrWhiteSpace(user.Username) || user.Id <= 0)
        {
            context.Result = new UnauthorizedObjectResult("Unauthorized, invalid user info");
            return;
        }

        userContext.Set(user, session.Sid, raw);

        logger.LogDebug("认证通过：用户 {UserId} 会话 {Sid} 路径 {Path}", user.Id, session.Sid, path);
    }

    /// <summary>
    /// 从 Authorization 头里取出凭据，兼容带 Bearer 前缀和不带前缀两种写法
    /// </summary>
    /// <param name="header">Authorization 头的原始值</param>
    /// <returns>凭据；取不到时返回空串</returns>
    private static string ExtractBearerToken(string header)
    {
        header = header.Trim();
        if (header.Length == 0) return string.Empty;

        var parts = header.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length == 2 && parts[0].Equals("Bearer", StringComparison.OrdinalIgnoreCase)) return parts[1];

        return parts.Length == 1 ? parts[0] : string.Empty;
    }
}
