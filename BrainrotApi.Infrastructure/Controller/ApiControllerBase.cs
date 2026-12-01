using Microsoft.AspNetCore.Mvc;

namespace BrainrotApi.Infrastructure.Controller;

/// <summary>
///     管理后台的控制器基类：统一挂载 <c>/api</c> 前缀
/// </summary>
/// <remarks>
///     对应 new-api: router/api-router.go 的 <c>/api</c> 路由组。
///     派生控制器不要再声明类级 <c>[Route]</c>，子路径一律写在 action 上。
///     <para>
///         MVC 取「最靠近派生类的那一层路由特性」：派生类一旦自己写了类级路由，
///         基类这条前缀会被整层丢弃，而不是拼在前面。
///     </para>
///     <para>
///         <c>[ApiController]</c> 也放在这里，派生类会自动继承，不用重复标注。
///     </para>
/// </remarks>
[ApiController]
[Route("/api")]
public abstract class ApiControllerBase
{
}
