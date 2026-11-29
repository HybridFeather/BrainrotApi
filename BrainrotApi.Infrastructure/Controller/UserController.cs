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
///     这里只做路由与参数传递，不写任何业务逻辑；校验、会话、cookie、响应组装都在 Service 里。
/// </remarks>
/// <param name="authSessionService">会话服务</param>
[ApiController]
[Route("api/infra/user")]
public class UserController(AuthSessionService authSessionService)
{
    /// <summary>
    ///     密码登录，成功后下发访问令牌与会话 cookie
    /// </summary>
    /// <param name="request">登录请求</param>
    /// <returns>访问令牌、会话信息与当前用户</returns>
    [HttpPost]
    [Route("login")]
    public Task<LoginResponse> LoginAsync(LoginRequest request)
        => authSessionService.LoginAsync(request.Username, request.Password);
}
