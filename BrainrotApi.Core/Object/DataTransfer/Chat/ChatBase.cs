using System.Text.Json.Serialization;

namespace BrainrotApi.Core.Object.DataTransfer.Chat;

/// <summary>
///     所有 chat DTO 的基类
/// </summary>
/// <remarks>
///     只放一个演示开关：请求带上 <c>fail = true</c> 时，模拟上游会在流式输出过程中按概率报错，
///     用来验证网关对「流中途失败」的处理。
///     <para>
///         默认值 false 且序列化时省略，所以响应体会照旧干净——只有真正传了 true 才会出现在 JSON 里。
///     </para>
/// </remarks>
public record ChatBase
{
    /// <summary>
    ///     是否让模拟上游在输出过程中随机报错
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    [JsonPropertyName("fail")]
    public bool Fail { get; init; }
}
