using BrainrotApi.Console.Filter;
using BrainrotApi.Console.Object.DataTransfer.User;
using BrainrotApi.Console.Service;
using Microsoft.AspNetCore.Mvc;

namespace BrainrotApi.Console.Controller.v1;

/// <summary>
/// 用户Controller
/// </summary>
[ApiController]
[Route("api/v1/user")]
[ServiceFilter(typeof(AuthenticateFilter), Order = -1000)]
public class UserController(UserService service) : ControllerBase
{
    /// <summary>
    /// 会话状态：前端每次刷新页面调一次，确认令牌有效并取回账号信息
    /// </summary>
    /// <returns>用户名、昵称与邮箱</returns>
    [HttpGet]
    [Route("status")]
    public async Task<StatusResponse> StatusAsync() => await service.StatusAsync();

    /// <summary>
    /// 概览页数据，一次返回指标卡、近七天趋势、模型占比与最近请求
    /// </summary>
    /// <returns>概览页需要的全部数据</returns>
    [HttpGet]
    [Route("overview")]
    public async Task<OverviewResponse> OverviewAsync()
        => await service.OverviewAsync();

    /// <summary>
    /// 当前用户可用的模型
    /// </summary>
    /// <returns>去重排序后的模型名，没有任何授权时为空列表</returns>
    [HttpGet]
    [Route("models")]
    public async Task<List<string>> ModelsAsync() => await service.ModelsAsync();

    /// <summary>
    /// 当前用户可用的渠道分组
    /// </summary>
    /// <returns>按名字排序的渠道分组名，没有任何授权时为空列表</returns>
    [HttpGet]
    [Route("groups")]
    public async Task<List<string>> GroupsAsync() => await service.GroupsAsync();

    /// <summary>
    /// 钱包余额与累计用量
    /// </summary>
    /// <returns>剩余额度与累计已用额度</returns>
    [HttpGet]
    [Route("wallet")]
    public async Task<WalletResponse> WalletAsync() => await service.WalletAsync();
}
