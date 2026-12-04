using BrainrotApi.Console.Object.DataTransfer.Auth;
using BrainrotApi.Console.Service;
using Microsoft.AspNetCore.Mvc;

namespace BrainrotApi.Console.Controller.v1;

/// <summary>
/// 登录Controller
/// </summary>
[Route("/v1")]
public class AuthController(AuthService service) : V1Controller
{
    /// <summary>
    /// 密码登录，成功后下发访问令牌与会话 cookie
    /// </summary>
    /// <param name="request">登录请求</param>
    /// <returns>访问令牌、会话信息与当前用户</returns>
    [HttpPost]
    [Route("auth/login")]
    public async Task<LoginResponse> LoginAsync(LoginRequest request)
        => await service.LoginAsync(request.Username, request.Password);
}
