namespace BrainrotApi.MockAi.Service;

/// <summary>
///     四条假协议共用的演示文章
/// </summary>
/// <remarks>
///     内容与节奏写死在这里，四个控制器只负责把它包成各自协议的形状。
///     换成真实上游后整个类型都会被删掉。
/// </remarks>
public static class DemoArticle
{
    /// <summary>
    ///     演示文章正文
    /// </summary>
    public const string Text =
        "流式传输的核心不是让模型变快，而是把等待的时间摊平。传统请求要等整段文字全部生成完，再一次性交给客户端，" +
        "这段时间里浏览器只能转圈。流式反过来：模型每产出一小段，服务端就立刻把它写进连接，客户端收到多少就渲染多少。" +
        "用户看到文字一点点长出来，感受到的首字延迟从十几秒缩短到几百毫秒。代价是协议变复杂了——" +
        "一个 HTTP 响应里要装下许多独立的片段，每片自带结构，还得有一个明确的结束标记告诉客户端别再等了。" +
        "所以排错时不能用普通方式看响应体：它看起来像一堆残缺的 JSON，其实每一帧都是完整且可解析的。";

    /// <summary>
    ///     每帧之间的间隔，模拟模型逐字生成
    /// </summary>
    public static readonly TimeSpan FrameDelay = TimeSpan.FromMilliseconds(400);

    /// <summary>
    ///     每帧携带的字符数
    /// </summary>
    private const int FrameSize = 12;

    /// <summary>
    ///     把正文切成若干片
    /// </summary>
    /// <returns>逐片产出，最后一片可能更短</returns>
    /// <remarks>
    ///     按 UTF-16 码元切，所以要避开把代理对劈成两半。
    /// </remarks>
    public static IEnumerable<string> Slice()
    {
        for (var index = 0; index < Text.Length;)
        {
            var length = Math.Min(FrameSize, Text.Length - index);
            if (length > 1 && char.IsHighSurrogate(Text[index + length - 1]))
                length--;

            yield return Text.Substring(index, length);
            index += length;
        }
    }

    /// <summary>
    ///     演示用的 token 粗估
    /// </summary>
    /// <param name="text">待估文本</param>
    /// <returns>按字符数除 4 向上取整的值</returns>
    /// <remarks>
    ///     真实上游由模型自己给出用量，这里只是让四个协议都有数值可填。
    /// </remarks>
    public static int EstimateTokens(string text) => (int)Math.Ceiling(text.Length / 4.0);
}
