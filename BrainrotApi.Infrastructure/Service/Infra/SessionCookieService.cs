using BrainrotApi.Core.Security;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;

namespace BrainrotApi.Infrastructure.Service.Infra;

/// <summary>
///     登录会话 cookie 的读写
/// </summary>
/// <remarks>
///     对应 new-api: service/auth_session.go 的 <c>WriteRefreshCookie</c> /
///     <c>writeSessionHintCookie</c>。
///     两个 cookie 必须同时写、同时清，否则前端会靠猜来判断是否还有会话。
///     有 HTTP 副作用且依赖配置，因此是服务而不是 Util。
/// </remarks>
/// <param name="authOptions">认证配置，决定 cookie 的 Secure 标志与作用范围</param>
public class SessionCookieService(IOptions<AuthOptions> authOptions)
{
    /// <summary>
    ///     刷新令牌 cookie 名
    /// </summary>
    private const string RefreshCookieName = "brainrot_refresh";

    /// <summary>
    ///     会话提示 cookie 名，可被前端脚本读取
    /// </summary>
    private const string HintCookieName = "brainrot_has_session";

    /// <summary>
    ///     提示 cookie 的唯一取值
    /// </summary>
    private const string HintCookieValue = "1";

    /// <summary>
    ///     刷新令牌 cookie 的作用路径，只覆盖认证相关接口
    /// </summary>
    private const string RefreshCookiePath = "/api/user";

    /// <summary>
    ///     写入刷新令牌与提示 cookie
    /// </summary>
    /// <param name="response">HTTP 响应</param>
    /// <param name="rawToken">刷新令牌原文</param>
    /// <param name="sessionExpiresAt">会话过期时间，Unix 秒</param>
    public void WriteRefresh(HttpResponse response, string rawToken, long sessionExpiresAt)
    {
        var expires = DateTimeOffset.FromUnixTimeSeconds(sessionExpiresAt);
        var maxAge = (int)Math.Max((expires - DateTimeOffset.UtcNow).TotalSeconds, 1);
        var secure = authOptions.Value.SessionCookieSecure;

        response.Cookies.Append(RefreshCookieName, rawToken, new CookieOptions
        {
            Path = RefreshCookiePath,
            MaxAge = TimeSpan.FromSeconds(maxAge),
            Expires = expires,
            HttpOnly = true,
            Secure = secure,
            SameSite = SameSiteMode.Strict
        });

        WriteHint(response, maxAge, expires, secure);
    }

    /// <summary>
    ///     清空刷新令牌与提示 cookie
    /// </summary>
    /// <param name="response">HTTP 响应</param>
    public void ClearRefresh(HttpResponse response)
    {
        var past = DateTimeOffset.UnixEpoch;
        var secure = authOptions.Value.SessionCookieSecure;

        response.Cookies.Append(RefreshCookieName, string.Empty, new CookieOptions
        {
            Path = RefreshCookiePath,
            MaxAge = TimeSpan.Zero,
            Expires = past,
            HttpOnly = true,
            Secure = secure,
            SameSite = SameSiteMode.Strict
        });

        WriteHint(response, 0, past, secure);
    }

    private static void WriteHint(HttpResponse response, int maxAge, DateTimeOffset expires, bool secure)
    {
        // 提示 cookie 不放任何凭据，只声明"曾经签发过刷新令牌"，供前端冷启动判断要不要尝试刷新
        response.Cookies.Append(HintCookieName, maxAge > 0 ? HintCookieValue : string.Empty, new CookieOptions
        {
            Path = "/",
            MaxAge = TimeSpan.FromSeconds(maxAge),
            Expires = expires,
            HttpOnly = false,
            Secure = secure,
            SameSite = SameSiteMode.Strict
        });
    }
}
