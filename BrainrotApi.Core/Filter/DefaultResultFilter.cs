using BrainrotApi.Core.Object.DataTransfer;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Logging;

namespace BrainrotApi.Core.Filter;

/// <summary>
/// 统一响应包装过滤器：控制器直接返回业务对象，由本过滤器套上 BaseResponse 外壳
/// </summary>
public class DefaultResultFilter(ILogger<DefaultResultFilter> logger) : IAsyncResultFilter
{
    /// <summary>
    /// 把 Action 的返回值包装成统一结构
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
                    // 0 表示业务成功，失败码由异常过滤器与参数校验工厂给出
                    Code = 0,
                    Data = objectResult.Value
                };
                break;

            case EmptyResult:
            case null:
                // 无返回值的 Action，只回状态与业务结果
                context.Result = new ObjectResult(new BaseResponse<object>
                {
                    Code = 0
                })
                {
                    StatusCode = StatusCodes.Status200OK
                };
                break;
        }

        await next();
    }

    /// <summary>
    /// 判断一个 ObjectResult 是否还需要套外壳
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