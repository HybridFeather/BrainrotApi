using BrainrotApi.Core.Setting;
using Microsoft.Extensions.Options;

namespace BrainrotApi.Console.Service.Infra;

/// <summary>
/// 登录会话 cookie 的读写
/// </summary>
public class SessionCookieService(IOptions<AuthOptions> authOptions)
{
    /// <summary>
    /// 刷新令牌 cookie 名
    /// </summary>
    private const string RefreshCookieName = "brainrot_refresh";

    /// <summary>
    /// 会话提示 cookie 名，可被前端脚本读取
    /// </summary>
    private const string HintCookieName = "brainrot_has_session";

    /// <summary>
    /// 提示 cookie 的唯一取值
    /// </summary>
    private const string HintCookieValue = "1";

    /// <summary>
    /// 写入刷新令牌与提示 cookie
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
            MaxAge = TimeSpan.FromSeconds(maxAge),
            Expires = expires,
            HttpOnly = true,
            Secure = secure,
            SameSite = SameSiteMode.Strict
        });

        WriteHint(response, maxAge, expires, secure);
    }

    /// <summary>
    /// 读出刷新令牌原文
    /// </summary>
    /// <param name="request">HTTP 请求</param>
    /// <returns>cookie 不存在或为空时返回 null</returns>
    public string? ReadRefresh(HttpRequest request) =>
        request.Cookies.TryGetValue(RefreshCookieName, out var value) && !string.IsNullOrEmpty(value)
            ? value
            : null;

    /// <summary>
    /// 清空刷新令牌与提示 cookie
    /// </summary>
    /// <param name="response">HTTP 响应</param>
    public void ClearRefresh(HttpResponse response)
    {
        var past = DateTimeOffset.UnixEpoch;
        var secure = authOptions.Value.SessionCookieSecure;

        response.Cookies.Append(RefreshCookieName, string.Empty, new CookieOptions
        {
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