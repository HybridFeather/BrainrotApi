using System.Text.Json.Nodes;
using BrainrotApi.Gateway.Object.DataTransfer.Gateway;
using Microsoft.AspNetCore.Http;

namespace BrainrotApi.Gateway.Service.Gateway.Upstream;

/// <summary>
///     OpenAI 老接口适配器：<c>POST /v1/chat/completions</c>
/// </summary>
/// <remarks>
///     这是唯一一条**不做格式转换**的链路：客户端与上游形状相同，所以响应字节原样透传。
///     与其余三条形成对照——只有需要改形状时才解析，能不透传就不解析。
///     <para>
///         请求侧仍要动一处：上游默认不在流里给 <c>usage</c>，结算需要它，
///         所以替客户端补上 <c>stream_options.include_usage = true</c>。
///         改的是请求，响应依旧字节级透传。
///     </para>
/// </remarks>
public class OpenAiOldUpstream(HttpClient httpClient) : MockUpstreamBase(httpClient), IUpstream
{
    /// <summary>
    ///     上游名称
    /// </summary>
    public string Name => "openai-old";

    /// <summary>
    ///     走这条上游的模型名
    /// </summary>
    public string[] Models => ["openai-old"];

    /// <summary>
    ///     转发到老接口并原样透传响应
    /// </summary>
    /// <param name="request">客户端请求</param>
    /// <param name="response">客户端响应</param>
    /// <param name="cancellationToken">取消令牌</param>
    public async Task RelayAsync(ChatRequest request, HttpResponse response, CancellationToken cancellationToken)
    {
        var payload = new JsonObject
        {
            ["model"] = request.Model,
            ["messages"] = ChatOut.Messages(request),
            ["stream"] = request.Stream,
            ["stream_options"] = new JsonObject { ["include_usage"] = true }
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

        response.StatusCode = (int)upstream.StatusCode;
        response.ContentType = upstream.Content.Headers.ContentType?.ToString() ?? "application/json; charset=utf-8";

        await using var body = await upstream.Content.ReadAsStreamAsync(cancellationToken);

        if (request.Stream) await StartStreamAsync(response, cancellationToken);

        // 字节级透传：不解析、不重建，上游写什么就转发什么
        var buffer = new byte[4096];
        int read;
        while ((read = await body.ReadAsync(buffer, cancellationToken)) > 0)
        {
            await response.Body.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
            await response.Body.FlushAsync(cancellationToken);
        }
    }
}
