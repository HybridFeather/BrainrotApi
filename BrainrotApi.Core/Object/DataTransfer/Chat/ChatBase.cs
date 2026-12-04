using System.Text.Json.Serialization;

namespace BrainrotApi.Core.Object.DataTransfer.Chat;

/// <summary>
/// 所有 chat DTO 的基类
/// </summary>
public record ChatBase
{
    /// <summary>
    /// 成功输出多少帧之后开始报错
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    [JsonPropertyName("fail_after")]
    public int? FailAfter { get; init; }
}
