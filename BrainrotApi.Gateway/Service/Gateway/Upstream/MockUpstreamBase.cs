using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using BrainrotApi.Core.Serialization;
using BrainrotApi.Gateway.Object.DataTransfer.Gateway;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;

namespace BrainrotApi.Gateway.Service.Gateway.Upstream;

/// <summary>
///     上游适配器的共用部分：发请求、透传失败、切流式
/// </summary>
/// <remarks>
///     四个适配器的差异在「请求怎么拼、帧怎么解」，其余完全一样，放在这里。
/// </remarks>
public abstract class MockUpstreamBase(HttpClient httpClient)
{
    /// <summary>
    ///     模拟上游宿主的地址，与 <c>BrainrotApi.MockAi</c> 的 launchSettings 对应
    /// </summary>
    protected const string BaseUrl = "http://localhost:5154";

    /// <summary>
    ///     与全站一致的序列化选项
    /// </summary>
    protected static readonly JsonSerializerOptions JsonOptions = JsonSetup.CreateDefault();

    /// <summary>
    ///     把 JSON 包成请求体
    /// </summary>
    /// <param name="body">请求体</param>
    /// <returns>UTF-8 的 JSON 内容</returns>
    protected static StringContent Json(JsonNode body)
        => new(body.ToJsonString(JsonOptions), Encoding.UTF8, "application/json");

    /// <summary>
    ///     发送上游请求
    /// </summary>
    /// <param name="request">请求</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>上游响应</returns>
    /// <remarks>
    ///     <c>ResponseHeadersRead</c> 是流式的前提：默认的 <c>ResponseContentRead</c> 会等整个响应
    ///     读进内存才返回，SSE 是无限流，那样会直接挂死。
    /// </remarks>
    protected Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        => httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);

    /// <summary>
    ///     把上游的错误响应原样交给客户端
    /// </summary>
    /// <param name="response">客户端响应</param>
    /// <param name="upstream">上游响应</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <remarks>
    ///     上游 4xx / 5xx 属于「预期失败」，不改写成网关自己的错误形状：
    ///     调用方拿到的是真实上游语义，状态码也一致。
    /// </remarks>
    protected static async Task RelayFailureAsync(HttpResponse response, HttpResponseMessage upstream,
        CancellationToken cancellationToken)
    {
        response.StatusCode = (int)upstream.StatusCode;
        response.ContentType = upstream.Content.Headers.ContentType?.ToString() ?? "application/json; charset=utf-8";

        await response.WriteAsync(await upstream.Content.ReadAsStringAsync(cancellationToken), cancellationToken);
    }

    /// <summary>
    ///     关掉输出缓冲并把响应头先推出去
    /// </summary>
    /// <param name="response">客户端响应</param>
    /// <param name="cancellationToken">取消令牌</param>
    protected static async Task StartStreamAsync(HttpResponse response, CancellationToken cancellationToken)
    {
        if (response.HttpContext.Features.Get<IHttpResponseBodyFeature>() is { } bodyFeature)
            bodyFeature.DisableBuffering();

        await response.StartAsync(cancellationToken);
    }

    /// <summary>
    ///     尝试把一帧的数据解析成 JSON 对象
    /// </summary>
    /// <param name="data">帧内容</param>
    /// <param name="node">解析结果</param>
    /// <returns>解析成功返回 true</returns>
    protected static bool TryParse(string data, out JsonObject? node)
    {
        try
        {
            node = JsonNode.Parse(data) as JsonObject;
            return node is not null;
        }
        catch (JsonException)
        {
            node = null;
            return false;
        }
    }
}

/// <summary>
///     客户端请求里取文本、拼上游消息
/// </summary>
/// <remarks>
///     三条上游协议对「输入」的表述各不相同：OpenAI 老接口是 <c>messages</c> 数组，
///     新接口是 <c>input</c>，Claude 是 <c>messages</c>，Gemini 是 <c>contents.parts</c>。
///     转换只在适配器里做，这里只负责把客户端的消息取成纯文本。
/// </remarks>
internal static class ChatOut
{
    /// <summary>
    ///     把所有消息拼成一段纯文本
    /// </summary>
    /// <param name="request">客户端请求</param>
    /// <returns>拼好的文本，没有消息时为空串</returns>
    public static string PromptText(ChatRequest request)
    {
        var builder = new StringBuilder();
        foreach (var message in request.Messages)
        {
            if (builder.Length > 0) builder.Append('\n');
            builder.Append(TextOf(message.Content));
        }

        return builder.ToString();
    }

    /// <summary>
    ///     把消息列表转成上游要的 <c>messages</c> 数组
    /// </summary>
    /// <param name="request">客户端请求</param>
    /// <returns>上游格式的数组</returns>
    /// <remarks>
    ///     <c>content</c> 可能是字符串也可能是多模态数组，直接克隆原样带过去，
    ///     不为它造联合类型。
    /// </remarks>
    public static JsonArray Messages(ChatRequest request)
    {
        var array = new JsonArray();
        foreach (var message in request.Messages)
            array.Add(new JsonObject
            {
                ["role"] = message.Role,
                ["content"] = message.Content?.DeepClone()
            });

        return array;
    }

    /// <summary>
    ///     取一段内容的纯文本
    /// </summary>
    /// <param name="content">字符串或多模态数组</param>
    /// <returns>文本</returns>
    private static string TextOf(JsonNode? content)
    {
        if (content is null) return string.Empty;

        if (content is JsonValue value && value.TryGetValue<string>(out var text))
            return text ?? string.Empty;

        if (content is JsonArray parts)
            return string.Concat(parts.Select(part => part?["text"]?.GetValue<string>() ?? string.Empty));

        return content.ToJsonString();
    }
}
