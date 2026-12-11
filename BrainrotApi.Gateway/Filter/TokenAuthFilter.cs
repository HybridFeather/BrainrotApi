using BrainrotApi.Core.Constant;
using BrainrotApi.Core.Data.Repository.Infra;
using BrainrotApi.Core.Object.DataTransfer.Chat;
using System.Security.Cryptography;
using System.Text;
using BrainrotApi.Core.Data.Entity.Infra;
using BrainrotApi.Gateway.Repository.Gateway;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace BrainrotApi.Gateway.Filter;

/// <summary>
/// <c>/v1</c> 面的令牌鉴权
/// </summary>
public class TokenAuthFilter(
    TokenRepository tokenRepository,
    //UserRepository userRepository,
    ILogger<TokenAuthFilter> logger) : IAsyncAuthorizationFilter
{
    /// <summary>
    /// 校验请求携带的 API 令牌，通过后把令牌与用户信息写入上下文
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

        // 库里只存令牌明文的 SHA-256 指纹，按指纹等值查
        var token = await tokenRepository.GetByKeyHashAsync(TokenKeyHash(key));
        if (token is null)
        {
            logger.LogInformation("令牌不存在：路径 {Path}", http.Request.Path);
            Reject(context, StatusCodes.Status401Unauthorized, "令牌无效。");
            return;
        }

        // 状态不是启用、已过期、额度耗尽，对外一律"令牌无效"，不区分具体原因
        if (token.Status != TokenStatusEnum.Enabled)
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

        if (token is { UnlimitedQuota: false, RemainQuota: <= 0 })
        {
            logger.LogInformation("令牌额度已耗尽：令牌 {TokenId}", token.Id);
            Reject(context, StatusCodes.Status401Unauthorized, "令牌无效。");
            return;
        }

        // 软删用户的令牌仍然存在，但必须读作无效
        //var user = await userRepository.GetByIdAsync(token.UserId);
        UserEntity user = null;
        if (user is null)
        {
            logger.LogInformation("令牌所属用户不存在：令牌 {TokenId} 用户 {UserId}", token.Id, token.UserId);
            Reject(context, StatusCodes.Status401Unauthorized, "令牌无效。");
            return;
        }

        if (user.Status != UserStatusEnum.Enabled)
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
        items["TokenKey"] = token.KeyHint;
        items["UsingGroup"] = usingGroup;

        logger.LogDebug("令牌鉴权通过：令牌 {TokenId} 用户 {UserId} 分组 {Group} 路径 {Path}",
            token.Id, user.Id, usingGroup, http.Request.Path);
    }

    /// <summary>
    /// 从请求里取出凭据，并把各家协议的写法统一成 <c>Authorization</c> 头
    /// </summary>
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
    /// 规范化令牌文本：去掉 <c>Bearer</c> 前缀、<c>sk-</c> 前缀，并在连字符处截断
    /// </summary>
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
    /// 以 OpenAI 错误格式结束请求
    /// </summary>
    /// <summary>
    /// 计算令牌明文的 SHA-256 指纹，与 new-api 的 KeyHash 列一致：小写十六进制
    /// </summary>
    /// <param name="key">已规范化的令牌明文</param>
    /// <returns>指纹</returns>
    private static string TokenKeyHash(string key) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(key))).ToLowerInvariant();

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
