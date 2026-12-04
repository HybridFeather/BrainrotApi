using System.Net;
using BrainrotApi.Core.Object.DataTransfer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Logging;

namespace BrainrotApi.Core.Filter;

/// <summary>
/// 自定义异常过滤器：把未处理异常统一转成 BaseResponse
/// </summary>
public class DefaultExceptionFilter(ILogger<DefaultExceptionFilter> logger) : IAsyncExceptionFilter
{
    /// <summary>
    /// 捕获异常并输出统一结构，HTTP 状态码保持 200，业务结果由 code 表达
    /// </summary>
    /// <param name="context">异常上下文</param>
    public Task OnExceptionAsync(ExceptionContext context)
    {
        logger.LogError(context.Exception, "请求处理失败：{Path}", context.HttpContext.Request.Path);

        var response = new BaseResponse<object>
        {
            // 未处理异常一律按服务端故障上报，前端不据此判定登录态
            Code = (int)HttpStatusCode.InternalServerError,
            Message = $"Error: {context.Exception.Message}"
        };

        context.Result = new ObjectResult(response)
        {
            StatusCode = (int)HttpStatusCode.OK
        };

        // 标记异常已处理，避免继续向上抛出
        context.ExceptionHandled = true;

        return Task.CompletedTask;
    }
}