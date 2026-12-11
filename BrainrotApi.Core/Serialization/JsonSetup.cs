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
    /// 把统一约定应用到一份已有的序列化选项上，宿主注册 MVC 时用它
    /// </summary>
    /// <param name="options">要修改的选项实例，由框架提供且只读属性，只能逐项设置</param>
    public static void Apply(JsonSerializerOptions options)
    {
        options.PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower;
        // 不设置 DictionaryKeyPolicy：字典的 key 通常是模型名、渠道名等外部标识，不能改写
        options.PropertyNameCaseInsensitive = false;
        options.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
        // 仅返回 JSON、不嵌入 HTML，因此放开非 ASCII 转义，中文消息可读
        options.Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping;
        options.WriteIndented = false;
    }

    /// <summary>
    /// 创建默认序列化选项：属性名默认转换为全小写下划线分隔
    /// </summary>
    /// <returns>未注册到 DI 的只读选项，调用方按需缓存一份复用</returns>
    public static JsonSerializerOptions CreateDefault()
    {
        var options = new JsonSerializerOptions();
        Apply(options);
        return options;
    }
}
