using System.Runtime.CompilerServices;
using System.Text;

namespace BrainrotApi.Gateway.Service.Gateway.Upstream;

/// <summary>
/// 一帧 SSE
/// </summary>
/// <param name="Name"><c>event:</c> 行的值；没有这个字段时为 null</param>
/// <param name="Data">若干 <c>data:</c> 行按规范用换行拼起来的内容</param>
public record SseEvent(string? Name, string Data);

/// <summary>
/// 上游 SSE 的读取器
/// </summary>
public static class SseReader
{
    /// <summary>
    /// 逐帧读上游流
    /// </summary>
    /// <param name="stream">上游响应体流</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>按到达顺序逐帧产出</returns>
    public static async IAsyncEnumerable<SseEvent> ReadAsync(Stream stream,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        using var reader = new StreamReader(stream, Encoding.UTF8, false, 8192, true);

        string? name = null;
        var data = new StringBuilder();

        while (await reader.ReadLineAsync(cancellationToken) is { } line)
        {
            if (line.Length == 0)
            {
                if (name is not null || data.Length > 0)
                {
                    yield return new SseEvent(name, data.ToString());
                    name = null;
                    data.Clear();
                }

                continue;
            }

            if (line[0] == ':')
                continue; // 注释行，常见于心跳

            if (line.StartsWith("event:", StringComparison.Ordinal))
            {
                name = line[6..].Trim();
                continue;
            }

            if (line.StartsWith("data:", StringComparison.Ordinal))
            {
                // 冒号后那个空格是可选的，去掉一个即可，剩下的内容原样保留
                var payload = line[5..];
                if (payload.StartsWith(' ')) payload = payload[1..];

                if (data.Length > 0) data.Append('\n');
                data.Append(payload);
            }

            // id: / retry: 暂时用不到，忽略
        }

        // 上游没发最后一个空行就断开时，把攒下的内容也交出去
        if (name is not null || data.Length > 0)
            yield return new SseEvent(name, data.ToString());
    }
}
