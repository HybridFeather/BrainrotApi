using Microsoft.AspNetCore.Mvc;

namespace BrainrotApi.Infrastructure.Controller;

/// <summary>
///     管理后台的控制器基类：统一挂载 <c>/api</c> 前缀
/// </summary>
[ApiController]
[Route("/api")]
public abstract class ApiControllerBase
{
}
