using BrainrotApi.Console.Filter;
using BrainrotApi.Console.Object.DataTransfer.Subscription;
using BrainrotApi.Console.Service;
using Microsoft.AspNetCore.Mvc;

namespace BrainrotApi.Console.Controller.v1;

/// <summary>
/// 订阅Controller
/// </summary>
[ApiController]
[Route("api/v1/subscription")]
[ServiceFilter(typeof(AuthenticateFilter), Order = -1000)]
public class SubscriptionController(SubscriptionService service) : ControllerBase
{
    /// <summary>
    /// 我的订阅列表
    /// </summary>
    /// <param name="request">分页参数</param>
    /// <returns>当前页数据与总条数</returns>
    [HttpPost]
    [Route("list")]
    public async Task<SearchResponse> ListAsync(SearchRequest request)
        => await service.ListAsync(request);
}
