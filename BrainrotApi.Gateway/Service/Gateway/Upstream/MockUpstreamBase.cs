using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using BrainrotApi.Core.Object.DataTransfer.Chat;
using BrainrotApi.Core.Object.DataTransfer.Model;
using BrainrotApi.Core.Response;
using BrainrotApi.Core.Serialization;
using Microsoft.AspNetCore.Http;

namespace BrainrotApi.Gateway.Service.Gateway.Upstream;

/// <summary>
/// 上游适配器的共用部分：发请求、透传失败、切流式
/// </summary>
public abstract class MockUpstreamBase(HttpClient httpClient)
{
    /// <summary>
    /// 模拟上游宿主的地址，与 <c>BrainrotApi.MockAi</c> 的 launchSettings 对应
    /// </summary>
    protected const string BaseUrl = "http://localhost:5154";

    /// <summary>
    /// 与全站一致的序列化选项
    /// </summary>
    protected static readonly JsonSerializerOptions JsonOptions = JsonSetup.CreateDefault();

    /// <summary>
    /// 把请求 DTO 包成请求体
    /// </summary>
    /// <param name="body">请求 DTO</param>
    /// <returns>UTF-8 的 JSON 内容</returns>
    protected static StringContent Json(object body)
        => new(JsonSerializer.Serialize(body, JsonOptions), Encoding.UTF8, "application/json");

    /// <summary>
    /// 发送上游请求
    /// </summary>
    /// <param name="request">请求</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>上游响应</returns>
    protected Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        => httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);

    /// <summary>
    /// 把上游的错误响应原样交给客户端
    /// </summary>
    /// <param name="response">客户端响应</param>
    /// <param name="upstream">上游响应</param>
    /// <param name="cancellationToken">取消令牌</param>
    protected static async Task RelayFailureAsync(HttpResponse response, HttpResponseMessage upstream,
        CancellationToken cancellationToken)
    {
        var contentType = upstream.Content.Headers.ContentType?.ToString() ?? ClientResponseWriter.JsonContentType;
        var body = await upstream.Content.ReadAsStringAsync(cancellationToken);

        await ClientResponseWriter.WriteBodyAsync(response, (int)upstream.StatusCode, contentType, body,
            cancellationToken);
    }

    /// <summary>
    /// 尝试把一帧的数据解析成 JSON 对象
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
/// 客户端请求里取文本、拼上游消息
/// </summary>
internal static class ChatOut
{
    /// <summary>
    /// 把所有消息拼成一段纯文本
    /// </summary>
    /// <param name="request">客户端请求</param>
    /// <returns>拼好的文本，没有消息时为空串</returns>
    public static string PromptText(ChatGptRequest request)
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
    /// 把消息列表转成上游要的 <c>messages</c> 数组
    /// </summary>
    /// <param name="request">客户端请求</param>
    /// <returns>上游格式的列表</returns>
    public static List<ChatGptMessage> Messages(ChatGptRequest request)
        => [.. request.Messages.Select(message => new ChatGptMessage
        {
            Role = message.Role,
            Content = message.Content?.DeepClone()
        })];

    /// <summary>
    /// 取一段内容的纯文本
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
