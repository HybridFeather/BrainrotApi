using Microsoft.AspNetCore.Mvc;

namespace BrainrotApi.Gateway.Controller;

/// <summary>
///     /v1 面的控制器基类：统一挂载 <c>/v1</c> 前缀
/// </summary>
[ApiController]
[Route("v1")]
public abstract class V1ControllerBase
{
}
