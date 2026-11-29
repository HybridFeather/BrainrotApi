using BrainrotApi.Core.Security;
using BrainrotApi.Infrastructure.Object.DataTransfer.Infra;
using BrainrotApi.Infrastructure.Service.Infra;
using Microsoft.AspNetCore.Mvc;

namespace BrainrotApi.Infrastructure.Controller;

/// <summary>
///     用户接口
/// </summary>
/// <remarks>
///     对应 new-api: router/api-router.go 的 <c>/api/user/*</c> 与 controller/user.go。
///     控制器名与路由前缀保持一致：UserController ↔ <c>api/user</c>。
///     登录接口不挂认证过滤器——此时还没有令牌。
/// </remarks>
/// <param name="authSessionService">会话服务</param>
/// <param name="httpContextAccessor">HTTP 上下文访问器，用于取来源信息</param>
/// <param name="sessionCookieService">会话 cookie 读写</param>
[ApiController]
[Route("api/user")]
public class UserController(
    AuthSessionService authSessionService,
    IHttpContextAccessor httpContextAccessor,
    SessionCookieService sessionCookieService)
{
    /// <summary>
    ///     密码登录，成功后下发访问令牌与会话 cookie
    /// </summary>
    /// <param name="request">登录请求</param>
    /// <returns>访问令牌、会话信息与当前用户</returns>
    [HttpPost]
    [Route("login")]
    public async Task<LoginResponse> LoginAsync(LoginRequest request)
    {
        var http = httpContextAccessor.HttpContext
                   ?? throw new InvalidOperationException("当前请求没有 HttpContext。");

        var (bundle, user) = await authSessionService.LoginAsync(
            request.Username,
            request.Password,
            http.Connection.RemoteIpAddress?.ToString() ?? string.Empty,
            http.Request.Headers.UserAgent.ToString());

        // 刷新令牌只进 httpOnly cookie，不出现在响应体里
        sessionCookieService.WriteRefresh(http.Response, bundle.RefreshToken, bundle.Session.ExpiresAt);

        return new LoginResponse
        {
            AccessToken = bundle.AccessToken,
            TokenType = bundle.TokenType,
            AccessExpiresAt = bundle.AccessExpiresAt,
            Session = new SessionResponse
            {
                Sid = bundle.Session.Sid,
                Current = true,
                LoginMethod = bundle.Session.LoginMethod,
                Ip = bundle.Session.Ip,
                UserAgent = bundle.Session.UserAgent,
                CreatedAt = bundle.Session.CreatedAt,
                LastActiveAt = bundle.Session.LastActiveAt,
                ExpiresAt = bundle.Session.ExpiresAt
            },
            User = new UserResponse
            {
                Id = user.Id,
                Username = user.Username,
                DisplayName = user.DisplayName,
                Role = user.Role,
                RoleId = user.RoleId,
                Status = (int)user.Status,
                Email = user.Email,
                Quota = user.Quota,
                UsedQuota = user.UsedQuota,
                RequestCount = user.RequestCount,
                Setting = user.Setting
            }
        };
    }
}
