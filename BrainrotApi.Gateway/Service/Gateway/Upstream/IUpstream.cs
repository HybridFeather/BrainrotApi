using BrainrotApi.Core.Object.DataTransfer.Chat;
using BrainrotApi.Core.Object.DataTransfer.Model;
using Microsoft.AspNetCore.Http;

namespace BrainrotApi.Gateway.Service.Gateway.Upstream;

/// <summary>
/// 一个上游协议的适配器
/// </summary>
public interface IUpstream
{
    /// <summary>
    /// 上游名称，仅用于日志与演示页展示
    /// </summary>
    string Name { get; }

    /// <summary>
    /// 把客户端请求转发到上游，并按 OpenAI 格式写出响应
    /// </summary>
    /// <param name="request">客户端请求，OpenAI 形状</param>
    /// <param name="response">客户端响应，由适配器直接写</param>
    /// <param name="cancellationToken">取消令牌</param>
    Task RelayAsync(ChatGptRequest request, HttpResponse response, CancellationToken cancellationToken);
}
