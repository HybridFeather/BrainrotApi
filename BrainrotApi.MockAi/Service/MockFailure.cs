namespace BrainrotApi.MockAi.Service;

/// <summary>
///     模拟上游的失败注入
/// </summary>
/// <remarks>
///     对应请求体里的 <c>fail_after</c>：成功输出 N 帧之后开始报错。
///     做成确定性而非概率，是为了让「流中途失败」这条路径可以被写进验证步骤，
///     而不是靠运气撞到。
/// </remarks>
public static class MockFailure
{
    /// <summary>
    ///     判断这一帧是否该改成错误
    /// </summary>
    /// <param name="failAfter">请求里的 <c>fail_after</c>，null 表示不注入</param>
    /// <param name="emitted">已经成功输出的帧数</param>
    /// <returns>该报错时返回 true</returns>
    /// <remarks>
    ///     <c>failAfter = 0</c> 表示第一帧就失败，一帧正文都不出。
    /// </remarks>
    public static bool ShouldFail(int? failAfter, int emitted) => failAfter is { } limit && emitted >= limit;
}
