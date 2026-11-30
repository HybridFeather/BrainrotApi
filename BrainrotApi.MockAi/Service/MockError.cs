namespace BrainrotApi.MockAi.Service;

/// <summary>
///     模拟上游的报错文案
/// </summary>
/// <remarks>
///     两种典型失败：网络层（连接被重置、读超时）与内容层（审核不通过）。
///     真实上游也是这么分的，前者通常给 5xx，后者在不同家给 4xx 或直接在流里报错。
/// </remarks>
public static class MockError
{
    private static readonly string[] Messages =
    [
        "upstream connection reset by peer",
        "upstream read timeout after 60s",
        "内容检测未通过：生成的文本违反了使用政策",
        "invalid content: response blocked by provider safety filter"
    ];

    /// <summary>
    ///     随机取一条错误文案
    /// </summary>
    /// <returns>错误说明</returns>
    public static string NextMessage() => Messages[Random.Shared.Next(Messages.Length)];
}
