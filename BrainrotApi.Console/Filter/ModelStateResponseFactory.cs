using BrainrotApi.Core.Filter;
using BrainrotApi.Core.Object.DataTransfer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;

namespace BrainrotApi.Console.Filter;

/// <summary>
/// 模型校验失败时的统一响应
/// </summary>
public class ModelStateResponseFactory(ILogger<ModelStateResponseFactory> logger)
{
    /// <summary>
    /// 把 ModelState 中的错误汇总成一个 BaseResponse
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
            // 与 HTTP 400 一致：参数不合法属于调用方错误
            Code = StatusCodes.Status400BadRequest,
            Message = messages.Length > 0 ? string.Join("；", messages) : "请求参数不合法。"
        })
        {
            StatusCode = StatusCodes.Status400BadRequest
        };
    }
}