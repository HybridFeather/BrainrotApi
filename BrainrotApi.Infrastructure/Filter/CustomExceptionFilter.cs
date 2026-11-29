using System.Net;
using BrainrotApi.Infrastructure.Object.DataTransfer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Logging;

namespace BrainrotApi.Infrastructure.Filter;

/// <summary>
///     自定义异常过滤器：把未处理异常统一转成 BaseResponse
/// </summary>
/// <param name="logger">日志器</param>
public class CustomExceptionFilter(ILogger<CustomExceptionFilter> logger) : IAsyncExceptionFilter
{
    /// <summary>
    ///     捕获异常并输出统一结构，HTTP 状态码保持 200，业务结果由 success 表达
    /// </summary>
    /// <param name="context">异常上下文</param>
    public Task OnExceptionAsync(ExceptionContext context)
    {
        logger.LogError(context.Exception, "请求处理失败：{Path}", context.HttpContext.Request.Path);

        var response = new BaseResponse<object>
        {
            Success = false,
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
