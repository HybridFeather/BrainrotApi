using System.Text.Encodings.Web;
using System.Text.Json;

namespace BrainrotApi.MockAi.Service;

/// <summary>
/// 模拟上游的 JSON 序列化选项
/// </summary>
public static class MockJson
{
    /// <summary>
    /// 全局复用的一份只读选项
    /// </summary>
    public static readonly JsonSerializerOptions Options = new()
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        WriteIndented = false
    };
}
