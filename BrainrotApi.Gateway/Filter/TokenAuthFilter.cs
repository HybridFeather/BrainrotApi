using BrainrotApi.Core.Constant;
using BrainrotApi.Core.Data.Repository.Gateway;
using BrainrotApi.Core.Data.Repository.Infra;
using BrainrotApi.Gateway.Object.DataTransfer.Gateway;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Logging;

namespace BrainrotApi.Gateway.Filter;

/// <summary>
///     <c>/v1</c> 面的令牌鉴权
/// </summary>
/// <remarks>
///     对应 new-api: middleware/auth.go 的 <c>TokenAuth</c>。
///     与管理面的 <see cref="AuthenticateFilter" /> 是两套凭据：这里认 <c>sk-</c> 开头的 API 令牌，
///     按 <c>gateway_tokens.key</c> 查库；管理面认 JWT 加服务端会话。
///     <para>
///         整体挂在网关宿主的全部控制器上，与 Go 版把中间件挂在 <c>/v1</c> 路由组是同一个效果。
///     </para>
///     <para>
///         尚未实现的分支：IP 白名单（<c>allow_ips</c> 的 CIDR 匹配）、分组可用性与倍率校验、
///         令牌模型白名单、WebSocket 子协议取凭据、<c>mj-api-secret</c> 回退。
///         这些依赖全局设置或额外协议适配，接入时补齐。
///     </para>
/// </remarks>
public class TokenAuthFilter(
    TokenRepository tokenRepository,
    UserRepository userRepository,
    ILogger<TokenAuthFilter> logger) : IAsyncAuthorizationFilter
{
    /// <summary>
    ///     校验请求携带的 API 令牌，通过后把令牌与用户信息写入上下文
    /// </summary>
    /// <param name="context">授权上下文</param>
    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        var http = context.HttpContext;

        var raw = ExtractCredential(http.Request);
        if (string.IsNullOrWhiteSpace(raw))
        {
            Reject(context, StatusCodes.Status401Unauthorized, "未提供 API 令牌。");
            return;
        }

        var key = NormalizeKey(raw);

        var token = await tokenRepository.GetByKeyAsync(key);
        if (token is null)
        {
            logger.LogInformation("令牌不存在：路径 {Path}", http.Request.Path);
            Reject(context, StatusCodes.Status401Unauthorized, "令牌无效。");
            return;
        }

        // 状态不是启用、已过期、额度耗尽，对外一律"令牌无效"，不区分具体原因
        if (token.Status != TokenStatus.Enabled)
        {
            logger.LogInformation("令牌状态不可用：令牌 {TokenId} 状态 {Status}", token.Id, token.Status);
            Reject(context, StatusCodes.Status401Unauthorized, "令牌无效。");
            return;
        }

        // expired_time 为 -1 表示永不过期
        if (token.ExpiredTime != -1 && token.ExpiredTime < DateTimeOffset.UtcNow.ToUnixTimeSeconds())
        {
            logger.LogInformation("令牌已过期：令牌 {TokenId}", token.Id);
            Reject(context, StatusCodes.Status401Unauthorized, "令牌无效。");
            return;
        }

        if (!token.UnlimitedQuota && token.RemainQuota <= 0)
        {
            logger.LogInformation("令牌额度已耗尽：令牌 {TokenId}", token.Id);
            Reject(context, StatusCodes.Status401Unauthorized, "令牌无效。");
            return;
        }

        // 软删用户的令牌仍然存在，但必须读作无效
        var user = await userRepository.GetByIdAsync(token.UserId);
        if (user is null)
        {
            logger.LogInformation("令牌所属用户不存在：令牌 {TokenId} 用户 {UserId}", token.Id, token.UserId);
            Reject(context, StatusCodes.Status401Unauthorized, "令牌无效。");
            return;
        }

        if (user.Status != UserStatus.Enabled)
        {
            logger.LogInformation("令牌所属用户已被禁用：令牌 {TokenId} 用户 {UserId}", token.Id, token.UserId);
            Reject(context, StatusCodes.Status403Forbidden, "用户已被禁用。");
            return;
        }

        // 令牌分组非空时覆盖用户分组；分组可用性校验依赖全局设置，暂未实现
        var usingGroup = string.IsNullOrEmpty(token.Group) ? user.Group : token.Group;

        var items = http.Items;
        items["TokenId"] = token.Id;
        items["UserId"] = user.Id;
        items["Username"] = user.Username;
        items["TokenKey"] = token.Key;
        items["UsingGroup"] = usingGroup;

        logger.LogDebug("令牌鉴权通过：令牌 {TokenId} 用户 {UserId} 分组 {Group} 路径 {Path}",
            token.Id, user.Id, usingGroup, http.Request.Path);
    }

    /// <summary>
    ///     从请求里取出凭据，并把各家协议的写法统一成 <c>Authorization</c> 头
    /// </summary>
    /// <remarks>
    ///     对应 new-api: middleware/auth.go 的 <c>TokenAuth</c> 前半段。
    ///     Anthropic 客户端用 <c>x-api-key</c>，Gemini 客户端用 query 的 <c>key</c> 或 <c>x-goog-api-key</c>，
    ///     OpenAI 客户端用 <c>Authorization</c>。
    /// </remarks>
    /// <param name="request">HTTP 请求</param>
    /// <returns>原始凭据，未提供时为空串</returns>
    private static string ExtractCredential(HttpRequest request)
    {
        var path = request.Path.Value ?? string.Empty;

        if (path.Contains("/v1/messages", StringComparison.Ordinal)
            || path.Contains("/v1/models", StringComparison.Ordinal))
        {
            var anthropicKey = request.Headers["x-api-key"].ToString();
            if (!string.IsNullOrEmpty(anthropicKey)) return anthropicKey;
        }

        if (path == "/v1/models"
            || path.StartsWith("/v1beta/models", StringComparison.Ordinal)
            || path.StartsWith("/v1beta/openai/models", StringComparison.Ordinal)
            || path.StartsWith("/v1/models/", StringComparison.Ordinal))
        {
            var queryKey = request.Query["key"].ToString();
            if (!string.IsNullOrEmpty(queryKey)) return queryKey;

            var googleKey = request.Headers["x-goog-api-key"].ToString();
            if (!string.IsNullOrEmpty(googleKey)) return googleKey;
        }

        return request.Headers.Authorization.ToString();
    }

    /// <summary>
    ///     规范化令牌文本：去掉 <c>Bearer</c> 前缀、<c>sk-</c> 前缀，并在连字符处截断
    /// </summary>
    /// <remarks>
    ///     对应 new-api: middleware/auth.go 的 <c>TokenAuth</c> 中间段。
    ///     截断是为了兼容客户端在令牌后附加自定义后缀的写法，数据库里存的是第一段。
    /// </remarks>
    /// <param name="raw">原始凭据</param>
    /// <returns>用于查库的令牌密钥</returns>
    private static string NormalizeKey(string raw)
    {
        var key = raw.Trim();
        if (key.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
            key = key[7..].Trim();

        if (key.StartsWith("sk-", StringComparison.Ordinal))
            key = key[3..];

        var separator = key.IndexOf('-');
        return separator > 0 ? key[..separator] : key;
    }

    /// <summary>
    ///     以 OpenAI 错误格式结束请求
    /// </summary>
    /// <param name="context">授权上下文</param>
    /// <param name="statusCode">HTTP 状态码</param>
    /// <param name="message">错误说明</param>
    private static void Reject(AuthorizationFilterContext context, int statusCode, string message)
    {
        context.Result = new ObjectResult(new OpenAiErrorResponse
        {
            Error = new OpenAiError { Message = message }
        })
        {
            StatusCode = statusCode
        };
    }
}
