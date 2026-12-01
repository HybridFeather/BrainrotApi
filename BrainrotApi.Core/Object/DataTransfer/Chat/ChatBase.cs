using System.Text.Json.Serialization;

namespace BrainrotApi.Core.Object.DataTransfer.Chat;

/// <summary>
///     所有 chat DTO 的基类
/// </summary>
/// <remarks>
///     只放一个**仅模拟上游认识**的调试开关：请求带上 <c>fail_after</c> 时，
///     <c>BrainrotApi.MockAi</c> 会在成功输出若干帧之后按协议约定报错，
///     用来验证网关对「流中途失败」的处理。
///     <para>
///         刻意做成**确定性**的：<c>fail_after = 3</c> 永远是「3 帧正文之后报错」，
///         同一个请求跑一百次结果一致，失败路径才可被断言。
///         早先按概率随机报错，看起来热闹，但既不能写进验证步骤，也不好复现。
///     </para>
///     <para>
///         真实上游会忽略这个字段（它不在任何一家的协议里），所以网关可以原样透传。
///         默认值为 null 且序列化时省略，响应体因此保持干净。
///     </para>
/// </remarks>
public record ChatBase
{
    /// <summary>
    ///     成功输出多少帧之后开始报错
    /// </summary>
    /// <remarks>
    ///     取 0 表示第一帧就失败（正文一帧都不出），取 1 表示出一帧正文再失败。
    ///     为 null 表示不制造失败。非流式请求下取任何值都会在写出响应前直接失败。
    /// </remarks>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    [JsonPropertyName("fail_after")]
    public int? FailAfter { get; init; }
}
