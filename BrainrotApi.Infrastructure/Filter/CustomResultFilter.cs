using BrainrotApi.Infrastructure.Object.DataTransfer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Logging;

namespace BrainrotApi.Infrastructure.Filter;

/// <summary>
///     统一响应包装过滤器：控制器直接返回业务对象，由本过滤器套上 BaseResponse 外壳
/// </summary>
/// <remarks>
///     只包装成功响应。已经封装过的（参数校验失败）与非 200 的响应
///     （认证失败、禁止访问等）原样放行，避免被伪装成 200 成功。
/// </remarks>
/// <param name="logger">日志器</param>
public class CustomResultFilter(ILogger<CustomResultFilter> logger) : IAsyncResultFilter
{
    /// <summary>
    ///     把 Action 的返回值包装成统一结构
    /// </summary>
    /// <param name="context">结果执行上下文</param>
    /// <param name="next">后续执行委托</param>
    public async Task OnResultExecutionAsync(ResultExecutingContext context, ResultExecutionDelegate next)
    {
        switch (context.Result)
        {
            case ObjectResult objectResult when ShouldWrap(objectResult):
                logger.LogDebug("包装响应：{Path}", context.HttpContext.Request.Path);
                objectResult.Value = new BaseResponse<object>
                {
                    Success = true,
                    Data = objectResult.Value
                };
                break;

            case EmptyResult:
            case null:
                // 无返回值的 Action，只回状态与业务结果
                context.Result = new ObjectResult(new BaseResponse<object>
                {
                    Success = true
                })
                {
                    StatusCode = StatusCodes.Status200OK
                };
                break;
        }

        await next();
    }

    /// <summary>
    ///     判断一个 ObjectResult 是否还需要套外壳
    /// </summary>
    /// <param name="result">Action 返回的结果对象</param>
    /// <returns>需要包装时返回 true</returns>
    private static bool ShouldWrap(ObjectResult result)
    {
        // 已经封装过的不再二次包装（参数校验失败由框架直接给出 BaseResponse）
        if (result.Value is BaseResponse<object>) return false;

        // 非 200 的响应保持原样，不能把 401 / 403 / 400 伪装成 200 成功
        return result.StatusCode is null or StatusCodes.Status200OK;
    }
}
