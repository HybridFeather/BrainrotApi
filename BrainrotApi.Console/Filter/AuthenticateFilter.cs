using BrainrotApi.Console.Service;
using BrainrotApi.Console.Service.Infra;
using BrainrotApi.Core.Constant;
using BrainrotApi.Core.Data.Entity.Infra;
using BrainrotApi.Core.Filter;
using BrainrotApi.Core.Security;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace BrainrotApi.Console.Filter;

/// <summary>
/// 用户鉴权：接受会话令牌，也接受个人访问令牌（PAT）
/// </summary>
public class AuthenticateFilter(
    ILogger<AuthenticateFilter> logger,
    JwtService jwtService,
    AuthService authSessionService,
    AccessTokenResolver accessTokenResolver)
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

        // isInternal 表示"这串东西是本系统签发的会话令牌（JWT 形状）"，跟"哪个系统"无关：
        // 浏览器登录拿到的令牌是 JWT，三段点分；个人访问令牌（PAT）是随机串，不可能长得像 JWT。
        // 所以解析不成 JWT 的凭据只可能是 PAT，转去按指纹查令牌表。
        var (identity, isInternal, parseError) = jwtService.ParseAccessToken(raw);
        if (!isInternal)
        {
            await AuthenticateByAccessTokenAsync(context, raw, path);
            return;
        }

        // 是 JWT，但签名、有效期、issuer/audience 校验没过，或者声明缺字段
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
            // 查会话表和用户表：会话被吊销、版本对不上、用户被禁用、auth_version 变了，都在这里挡住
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

        var items = http.Items;
        items["UserId"] = user.Id;
        items["Username"] = user.Username;
        items["RoleId"] = user.RoleId;
        items["SessionId"] = session.Sid;
        items["Token"] = raw;
        items["UseAccessToken"] = false;

        logger.LogDebug("认证通过：用户 {UserId} 会话 {Sid} 路径 {Path}", user.Id, session.Sid, path);
    }

    /// <summary>
    /// 用个人访问令牌认证：按指纹查出令牌与所属用户，再以该用户身份放行
    /// </summary>
    /// <param name="context">授权上下文</param>
    /// <param name="raw">令牌明文</param>
    /// <param name="path">请求路径，只用于日志</param>
    private async Task AuthenticateByAccessTokenAsync(AuthorizationFilterContext context, string raw, PathString path)
    {
        var http = context.HttpContext;

        // 审计过滤器排在鉴权之前，已经把同一个令牌查过了，这里直接用结果，不再重复查库
        var lookup = http.Items[AccessTokenAuditFilter.LookupKey] as AccessTokenLookup;
        if (lookup is null)
        {
            try
            {
                lookup = await accessTokenResolver.ResolveAsync(raw);
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "解析个人访问令牌失败：{Path}", path);
                context.Result = DatabaseError();
                return;
            }
        }

        // 库故障不能当成"令牌非法"，否则真令牌会被判成 401
        if (lookup.Error == AccessTokenLookupError.DatabaseError)
        {
            context.Result = DatabaseError();
            return;
        }

        if (lookup.User is null)
        {
            logger.LogDebug("个人访问令牌不存在：{Path}", path);
            context.Result = new UnauthorizedObjectResult("Unauthorized");
            return;
        }

        if (lookup.Error == AccessTokenLookupError.Expired)
        {
            logger.LogInformation("个人访问令牌已过期：用户 {UserId} 令牌 {TokenId} 路径 {Path}",
                lookup.User.Id, lookup.Token?.Id, path);
            context.Result = new UnauthorizedObjectResult("个人访问令牌已过期");
            return;
        }

        if (lookup.User.Status != UserStatus.Enabled)
        {
            logger.LogInformation("个人访问令牌所属用户已被禁用：用户 {UserId} 路径 {Path}",
                lookup.User.Id, path);
            context.Result = new UnauthorizedObjectResult("用户已被禁用");
            return;
        }

        if (string.IsNullOrWhiteSpace(lookup.User.Username) || lookup.User.Id <= 0)
        {
            context.Result = new UnauthorizedObjectResult("Unauthorized, invalid user info");
            return;
        }

        // new-api 还有一层按路由声明的 scope 校验（access_token_routes 表），这里没搬：
        // 当前 PAT 等同于"以该用户身份访问"，粒度限制等令牌管理页接进来再说
        var items = http.Items;
        items["UserId"] = lookup.User.Id;
        items["Username"] = lookup.User.Username;
        items["RoleId"] = lookup.User.RoleId;
        // 个人访问令牌不绑定浏览器会话，需要会话的下游逻辑要自己判断
        items["SessionId"] = string.Empty;
        items["Token"] = raw;
        items["UseAccessToken"] = true;
        items["AccessTokenId"] = lookup.Token?.Id ?? 0;
        items["AccessTokenRef"] = lookup.Fingerprint;

        logger.LogDebug("个人访问令牌认证通过：用户 {UserId} 令牌 {TokenId} 路径 {Path}",
            lookup.User.Id, lookup.Token?.Id, path);
    }

    /// <summary>
    /// 数据库故障时的统一响应
    /// </summary>
    private static ObjectResult DatabaseError() =>
        new("Database error, please contact the administrator")
        {
            StatusCode = StatusCodes.Status500InternalServerError
        };

    /// <summary>
    /// 从 Authorization 头里取出凭据，兼容带 Bearer 前缀和不带前缀两种写法
    /// </summary>
    /// <param name="header">Authorization 头的原始值</param>
    /// <returns>凭据；取不到时返回空串</returns>
    private string ExtractBearerToken(string header)
    {
        header = header.Trim();
        if (header.Length == 0) return string.Empty;

        var parts = header.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length == 2 && parts[0].Equals("Bearer", StringComparison.OrdinalIgnoreCase)) return parts[1];

        return parts.Length == 1 ? parts[0] : string.Empty;
    }
}
