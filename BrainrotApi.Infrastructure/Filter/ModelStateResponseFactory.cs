using BrainrotApi.Infrastructure.Object.DataTransfer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;

namespace BrainrotApi.Infrastructure.Filter;

/// <summary>
///     模型校验失败时的统一响应
/// </summary>
/// <remarks>
///     挂在 <c>ApiBehaviorOptions.InvalidModelStateResponseFactory</c> 上。
///     <c>[Required]</c> 这类校验特性失败时框架直接短路，Action 不会执行，
///     也不会抛异常——所以走不到 <see cref="CustomExceptionFilter" />，必须在这里接管。
///     做成实例服务而不是静态方法，是为了后续接入日志与多语言时不改动调用方：
///     文案要本地化时，在这里补一个 <c>IStringLocalizer</c> 依赖即可。
/// </remarks>
/// <param name="logger">日志器</param>
public class ModelStateResponseFactory(ILogger<ModelStateResponseFactory> logger)
{
    /// <summary>
    ///     把 ModelState 中的错误汇总成一个 BaseResponse
    /// </summary>
    /// <param name="context">Action 上下文，从中读取 ModelState</param>
    /// <returns>HTTP 400 与统一响应外壳</returns>
    public IActionResult Create(ActionContext context)
    {
        var messages = context.ModelState
            .Where(entry => entry.Value is { Errors.Count: > 0 })
            .SelectMany(entry => entry.Value!.Errors.Select(error =>
                string.IsNullOrWhiteSpace(error.ErrorMessage)
                    ? error.Exception?.Message ?? entry.Key
                    : error.ErrorMessage))
            .Where(message => !string.IsNullOrWhiteSpace(message))
            .Distinct()
            .ToArray();

        logger.LogDebug("参数校验失败：{Path}，原因：{Errors}",
            context.HttpContext.Request.Path,
            messages.Length > 0 ? string.Join("；", messages) : "未给出具体原因");

        return new ObjectResult(new BaseResponse<object>
        {
            Success = false,
            Message = messages.Length > 0 ? string.Join("；", messages) : "请求参数不合法。"
        })
        {
            StatusCode = StatusCodes.Status400BadRequest
        };
    }
}
