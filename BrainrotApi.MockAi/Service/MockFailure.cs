namespace BrainrotApi.MockAi.Service;

/// <summary>
/// 模拟上游的失败注入
/// </summary>
public static class MockFailure
{
    /// <summary>
    /// 判断这一帧是否该改成错误
    /// </summary>
    /// <param name="failAfter">请求里的 <c>fail_after</c>，null 表示不注入</param>
    /// <param name="emitted">已经成功输出的帧数</param>
    /// <returns>该报错时返回 true</returns>
    public static bool ShouldFail(int? failAfter, int emitted) => failAfter is { } limit && emitted >= limit;
}
