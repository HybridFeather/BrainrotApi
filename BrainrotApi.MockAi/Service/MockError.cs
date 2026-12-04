namespace BrainrotApi.MockAi.Service;

/// <summary>
/// 模拟上游的报错文案
/// </summary>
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
    /// 随机取一条错误文案
    /// </summary>
    /// <returns>错误说明</returns>
    public static string NextMessage() => Messages[Random.Shared.Next(Messages.Length)];
}
