using BrainrotApi.Gateway.Object.DataTransfer.Gateway;
using Microsoft.AspNetCore.Http;

namespace BrainrotApi.Gateway.Service.Gateway.Upstream;

/// <summary>
///     一个上游协议的适配器
/// </summary>
/// <remarks>
///     对应 new-api: <c>relay/channel/*</c> 里每个供应商的 <c>DoResponse</c> 那一半职责。
///     <para>
///         客户端永远只看到 OpenAI 的 <c>chat/completions</c>；协议差异全部收在适配器内部。
///         适配器自己写客户端响应，所以返回 <see cref="Task" /> 而不是 DTO——
///         流式响应不存在「返回一个对象」这回事。
///     </para>
/// </remarks>
public interface IUpstream
{
    /// <summary>
    ///     上游名称，仅用于日志与演示页展示
    /// </summary>
    string Name { get; }

    /// <summary>
    ///     匹配的模型名；客户端用模型名选择走哪条上游
    /// </summary>
    string[] Models { get; }

    /// <summary>
    ///     把客户端请求转发到上游，并按 OpenAI 格式写出响应
    /// </summary>
    /// <param name="request">客户端请求，OpenAI 形状</param>
    /// <param name="response">客户端响应，由适配器直接写</param>
    /// <param name="cancellationToken">取消令牌</param>
    Task RelayAsync(ChatRequest request, HttpResponse response, CancellationToken cancellationToken);
}
