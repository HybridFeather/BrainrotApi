using BrainrotApi.Infrastructure.Object.DataTransfer.Infra;
using BrainrotApi.Infrastructure.Service.Infra;
using Microsoft.AspNetCore.Mvc;

namespace BrainrotApi.Infrastructure.Controller;

/// <summary>
///     用户接口
/// </summary>
/// <remarks>
///     对应 new-api: router/api-router.go 的 <c>/api/user/*</c> 与 controller/user.go。
///     <c>/api</c> 前缀由基类 <see cref="ApiControllerBase" /> 统一挂载，
///     action 上的模板是 <c>infra/user/login</c>，拼起来为 <c>POST /api/infra/user/login</c>。
///     这里只做路由与参数传递，不写任何业务逻辑；校验、会话、cookie、响应组装都在 Service 里。
/// </remarks>
public class UserController(AuthSessionService service) : ApiControllerBase
{
    /// <summary>
    ///     密码登录，成功后下发访问令牌与会话 cookie
    /// </summary>
    /// <param name="request">登录请求</param>
    /// <returns>访问令牌、会话信息与当前用户</returns>
    [HttpPost]
    [Route("infra/user/login")]
    public async Task<LoginResponse> LoginAsync(LoginRequest request)
        => await service.LoginAsync(request.Username, request.Password);
}