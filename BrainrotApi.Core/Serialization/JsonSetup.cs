using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace BrainrotApi.Core.Serialization;

/// <summary>
/// 全解决方案统一的 JSON 序列化约定
/// 命名策略只作为兜底：字典以外的所有 DTO 属性仍必须显式标注
/// </summary>
public static class JsonSetup
{
    /// <summary>
    /// 创建默认序列化选项：属性名默认转换为全小写下划线分隔
    /// </summary>
    /// <returns>未注册到 DI 的只读选项，调用方按需缓存一份复用</returns>
    public static JsonSerializerOptions CreateDefault()
    {
        return new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
            // 不设置 DictionaryKeyPolicy：字典的 key 通常是模型名、渠道名等外部标识，不能改写
            PropertyNameCaseInsensitive = false,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
            // 仅返回 JSON、不嵌入 HTML，因此放开非 ASCII 转义，中文消息可读
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
            WriteIndented = false
        };
    }
}
