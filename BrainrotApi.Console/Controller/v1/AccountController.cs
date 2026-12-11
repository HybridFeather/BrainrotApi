using BrainrotApi.Console.Filter;
using BrainrotApi.Console.Object.DataTransfer.Account;
using BrainrotApi.Console.Service;
using Microsoft.AspNetCore.Mvc;

namespace BrainrotApi.Console.Controller.v1;

/// <summary>
/// 账户设置Controller
/// </summary>
[ApiController]
[Route("api/v1/account")]
[ServiceFilter(typeof(AuthenticateFilter), Order = -1000)]
public class AccountController(AccountService service) : ControllerBase
{
    /// <summary>
    /// 账户资料
    /// </summary>
    /// <returns>用户名、昵称与邮箱</returns>
    [HttpGet]
    [Route("info")]
    public async Task<AccountInfoResponse> InfoAsync() => await service.InfoAsync();

    /// <summary>
    /// 重命名
    /// </summary>
    /// <param name="request">新昵称</param>
    [HttpPost]
    [Route("rename")]
    public async Task RenameAsync(RenameRequest request)
        => await service.RenameAsync(request);

    /// <summary>
    /// 修改密码
    /// </summary>
    /// <param name="request">旧密码与新密码</param>
    [HttpPost]
    [Route("password/modify")]
    public async Task ModifyPasswordAsync(ModifyPasswordRequest request)
        => await service.ModifyPasswordAsync(request);
}
