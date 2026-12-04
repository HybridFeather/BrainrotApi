using System.IdentityModel.Tokens.Jwt;
using System.Text.Json.Nodes;
using BrainrotApi.Core.Data.Entity.Infra;
using BrainrotApi.Core.Data.Repository.Infra;
using BrainrotApi.Core.Security;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Logging;

namespace BrainrotApi.Core.Filter;

/// <summary>
/// 访问令牌审计：凡是用个人访问令牌（PAT）发起的请求，成功失败都落一条审计日志
/// </summary>
public class AccessTokenAuditFilter(
    ILogger<AccessTokenAuditFilter> logger,
    AccessTokenResolver resolver,
    AuditLogRepository repository)
    : IAsyncAuthorizationFilter, IAsyncAlwaysRunResultFilter
{
    /// <summary>
    /// 令牌查询结果在请求内的存放键，鉴权过滤器也读这里，省一次重复查库
    /// </summary>
    public const string LookupKey = "AccessTokenLookup";

    /// <summary>
    /// 审计分类，与 new-api 的 access_token 分类一致
    /// </summary>
    private const string Category = "access_token";

    /// <summary>
    /// 鉴权阶段：认出 PAT 就把查询结果挂到请求上，供审计和鉴权复用
    /// </summary>
    /// <param name="context">授权上下文</param>
    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        var http = context.HttpContext;
        var raw = ExtractToken(http.Request.Headers.Authorization.ToString());
        if (raw.Length == 0) return;

        // 本系统的会话令牌交给鉴权过滤器，这里只管非会话凭据
        if (LooksLikeConsoleToken(raw)) return;

        AccessTokenLookup lookup;
        try
        {
            lookup = await resolver.ResolveAsync(raw);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "解析访问令牌失败：{Path}", http.Request.Path);
            return;
        }

        // 查不到用户的也要留着，鉴权过滤器直接复用这个结果，不再重复查库
        http.Items[LookupKey] = lookup;
    }

    /// <summary>
    /// 结果阶段：响应写完后补上状态码，再落库
    /// </summary>
    /// <param name="context">结果执行上下文</param>
    /// <param name="next">后续执行委托</param>
    public async Task OnResultExecutionAsync(ResultExecutingContext context, ResultExecutionDelegate next)
    {
        await next();

        var http = context.HttpContext;
        // 查不到归属就不记；过期令牌仍归属到主人，好让人看到"有人拿过期令牌试过"
        if (http.Items[LookupKey] is not AccessTokenLookup lookup || lookup.User is null) return;

        var route = context.ActionDescriptor.AttributeRouteInfo?.Template ?? http.Request.Path.ToString();
        var status = http.Response.StatusCode;
        var entry = BuildEntry(http, lookup, route, status);

        try
        {
            await repository.InsertAsync(entry);
        }
        catch (Exception exception)
        {
            // 审计写失败不能反过来影响已经返回给客户端的响应
            logger.LogError(exception, "写入访问令牌审计日志失败：{Path}", http.Request.Path);
        }
    }

    /// <summary>
    /// 组装审计行
    /// </summary>
    /// <param name="http">当前请求</param>
    /// <param name="lookup">令牌查询结果</param>
    /// <param name="route">命中的路由模板</param>
    /// <param name="status">响应状态码</param>
    private AuditLogEntity BuildEntry(HttpContext http, AccessTokenLookup lookup, string route, int status)
    {
        var other = new JsonObject();
        if (lookup.Error.Length > 0)
        {
            other["op"] = new JsonObject
            {
                ["params"] = new JsonObject { ["failure_reason"] = lookup.Error }
            };
        }

        var content = http.Request.Method + " " + route;

        return new AuditLogEntity
        {
            EventId = Guid.NewGuid().ToString("N"),
            UserId = lookup.User!.Id,
            Username = lookup.User!.Username,
            ActorRole = lookup.User!.RoleId,
            CreatedAt = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
            Category = Category,
            TokenRef = lookup.Fingerprint,
            AuthMethod = "access_token",
            Ip = http.Connection.RemoteIpAddress?.ToString() ?? string.Empty,
            UserAgent = http.Request.Headers.UserAgent.ToString(),
            Method = http.Request.Method,
            Route = route,
            Status = status,
            // 认证失败在过滤器里直接返回 401 / 403，所以状态码足以判定成败
            Success = status < 400,
            RequestId = http.TraceIdentifier,
            Content = content,
            Other = other
        };
    }

    /// <summary>
    /// 取出头里的凭据，兼容带 Bearer 前缀和不带前缀两种写法
    /// </summary>
    /// <param name="header">Authorization 头的原始值</param>
    private static string ExtractToken(string header)
    {
        header = header.Trim();
        if (header.Length == 0) return string.Empty;

        var parts = header.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length == 2 && parts[0].Equals("Bearer", StringComparison.OrdinalIgnoreCase)) return parts[1];

        return parts.Length == 1 ? parts[0] : string.Empty;
    }

    /// <summary>
    /// 判断这个凭据是不是本系统的会话令牌
    /// </summary>
    /// <param name="raw">原始凭据</param>
    private bool LooksLikeConsoleToken(string raw)
    {
        // 只看结构能否解析：能解析的就是 JWT 会话令牌，PAT 是随机串，解析不了
        return new JwtSecurityTokenHandler().CanReadToken(raw);
    }
}
