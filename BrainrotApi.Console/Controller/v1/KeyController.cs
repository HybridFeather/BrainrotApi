using BrainrotApi.Console.Filter;
using BrainrotApi.Console.Object.DataTransfer.Key;
using BrainrotApi.Console.Service;
using Microsoft.AspNetCore.Mvc;

namespace BrainrotApi.Console.Controller.v1;

/// <summary>
/// 密钥Controller
/// </summary>
[ApiController]
[Route("api/v1/key")]
[ServiceFilter(typeof(AuthenticateFilter), Order = -1000)]
public class KeyController(KeyService service) : ControllerBase
{
    /// <summary>
    /// 查询
    /// </summary>
    /// <param name="request">筛选条件与分页</param>
    /// <returns>当前页数据与总数</returns>
    [HttpPost]
    [Route("list")]
    public async Task<SearchResponse> ListAsync(SearchRequest request)
        => await service.ListAsync(request);

    /// <summary>
    /// 详情
    /// </summary>
    /// <param name="request">密钥主键</param>
    /// <returns>密钥详情</returns>
    [HttpPost]
    [Route("info")]
    public async Task<InfoResponse> InfoAsync(InfoRequest request)
        => await service.InfoAsync(request);

    /// <summary>
    /// 新建
    /// </summary>
    /// <param name="request">创建参数</param>
    /// <returns>密钥详情与一次性明文</returns>
    [HttpPost]
    [Route("add")]
    public async Task<AddResponse> AddAsync(AddRequest request)
        => await service.AddAsync(request);

    /// <summary>
    /// 修改
    /// </summary>
    /// <param name="request">修改参数，含主键</param>
    [HttpPost]
    [Route("modify")]
    public async Task ModifyAsync(ModifyRequest request)
        => await service.ModifyAsync(request);

    /// <summary>
    /// 改成指定状态
    /// </summary>
    /// <param name="request">密钥主键与目标状态</param>
    [HttpPost]
    [Route("status")]
    public async Task StatusAsync(StatusRequest request)
        => await service.StatusAsync(request);

    /// <summary>
    /// 删除
    /// </summary>
    /// <param name="request">密钥主键</param>
    [HttpPost]
    [Route("delete")]
    public async Task DeleteAsync(DeleteRequest request)
        => await service.DeleteAsync(request);

    /// <summary>
    /// 调用网关所需的地址
    /// </summary>
    /// <returns>各条线路的对外地址</returns>
    [HttpGet]
    [Route("urls")]
    public async Task<UrlsResponse> UrlsAsync() => await service.UrlsAsync();
}
