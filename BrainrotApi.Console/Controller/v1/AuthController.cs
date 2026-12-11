using BrainrotApi.Console.Object.DataTransfer.Auth;
using BrainrotApi.Console.Service;
using Microsoft.AspNetCore.Mvc;

namespace BrainrotApi.Console.Controller.v1;

/// <summary>
/// 登录Controller
/// </summary>
[ApiController]
[Route("api/v1/auth")]
public class AuthController(AuthService service) : ControllerBase
{
    /// <summary>
    /// 用用户名或邮箱登录，成功后下发访问令牌与刷新 cookie
    /// </summary>
    /// <param name="request">登录请求</param>
    /// <returns>访问令牌、会话信息与当前用户</returns>
    [HttpPost]
    [Route("login")]
    public async Task<LoginResponse> LoginAsync(LoginRequest request)
        => await service.LoginAsync(request);

    /// <summary>
    /// 用刷新 cookie 换取新的访问令牌
    /// </summary>
    /// <returns>新的访问令牌、会话信息与当前用户</returns>
    [HttpPost]
    [Route("refresh")]
    public async Task<LoginResponse> RefreshAsync()
        => await service.RefreshAsync();

    /// <summary>
    /// 退出登录，吊销当前会话并清空刷新 cookie
    /// </summary>
    /// <returns>被吊销的会话标识</returns>
    [HttpPost]
    [Route("logout")]
    public async Task<LogoutResponse> LogoutAsync()
        => await service.LogoutAsync();

    /// <summary>
    /// 提交两步验证码，完成登录
    /// </summary>
    /// <param name="request">登录流程令牌与验证码</param>
    /// <returns>访问令牌、会话信息与当前用户</returns>
    [HttpPost]
    [Route("2fa")]
    public async Task<LoginResponse> Verify2FaAsync(TwoFactorVerifyRequest request)
        => await service.VerifyTwoFactorAsync(request);
}
