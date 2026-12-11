using BrainrotApi.Console.Filter;
using BrainrotApi.Console.Object.DataTransfer.Log;
using BrainrotApi.Console.Service;
using Microsoft.AspNetCore.Mvc;

namespace BrainrotApi.Console.Controller.v1;

/// <summary>
/// 日志Controller
/// </summary>
[ApiController]
[Route("api/v1/log")]
[ServiceFilter(typeof(AuthenticateFilter), Order = -1000)]
public class LogController(LogService service) : ControllerBase
{
    /// <summary>
    /// 使用记录列表，只返回消费日志
    /// </summary>
    /// <param name="request">筛选条件与分页</param>
    /// <returns>当前页数据与总条数</returns>
    [HttpPost]
    [Route("list")]
    public async Task<SearchResponse> ListAsync(SearchRequest request)
        => await service.ListAsync(request);
}
