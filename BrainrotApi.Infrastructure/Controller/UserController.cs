using BrainrotApi.Infrastructure.Object.DataTransfer.Infra;
using BrainrotApi.Infrastructure.Service.Infra;
using Microsoft.AspNetCore.Mvc;

namespace BrainrotApi.Infrastructure.Controller;

/// <summary>
///     用户接口
/// </summary>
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
