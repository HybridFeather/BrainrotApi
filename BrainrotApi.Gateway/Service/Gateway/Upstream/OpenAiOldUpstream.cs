using System.Text.Json.Nodes;
using BrainrotApi.Core.Object.DataTransfer.Chat;
using BrainrotApi.Core.Object.DataTransfer.Model;
using BrainrotApi.Core.Response;
using Microsoft.AspNetCore.Http;

namespace BrainrotApi.Gateway.Service.Gateway.Upstream;

/// <summary>
/// OpenAI 老接口适配器：<c>POST /v1/chat/completions</c>
/// </summary>
public class OpenAiOldUpstream(HttpClient httpClient) : MockUpstreamBase(httpClient), IUpstream
{
    /// <summary>
    /// 上游名称
    /// </summary>
    public string Name => "openai-old";

    /// <summary>
    /// 转发到老接口并原样透传响应
    /// </summary>
    /// <param name="request">客户端请求</param>
    /// <param name="response">客户端响应</param>
    /// <param name="cancellationToken">取消令牌</param>
    public async Task RelayAsync(ChatGptRequest request, HttpResponse response, CancellationToken cancellationToken)
    {
        var payload = new ChatGptRequest
        {
            Model = request.Model,
            Messages = ChatOut.Messages(request),
            Stream = request.Stream,
            StreamOptions = new ChatGptStreamOptions { IncludeUsage = true },
            FailAfter = request.FailAfter
        };

        using var message = new HttpRequestMessage(HttpMethod.Post, $"{BaseUrl}/v1/chat/completions")
        {
            Content = Json(payload)
        };

        using var upstream = await SendAsync(message, cancellationToken);

        if (!upstream.IsSuccessStatusCode)
        {
            await RelayFailureAsync(response, upstream, cancellationToken);
            return;
        }

        await using var body = await upstream.Content.ReadAsStreamAsync(cancellationToken);

        if (request.Stream)
        {
            // 头由传输层统一设：Cache-Control 与 X-Accel-Buffering 少了任何一个，流都会被中间层攒住
            await ClientResponseWriter.StartSseAsync(response, cancellationToken);
        }
        else
        {
            response.StatusCode = (int)upstream.StatusCode;
            response.ContentType = upstream.Content.Headers.ContentType?.ToString() ?? ClientResponseWriter.JsonContentType;
        }

        // 字节级透传：不解析、不重建，上游写什么就转发什么
        await ClientResponseWriter.CopyStreamAsync(response, body, cancellationToken);
    }
}
