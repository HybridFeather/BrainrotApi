using System.Text.Json;

namespace BrainrotApi.Core.Setting;

/// <summary>
///     设置值解析失败
/// </summary>
/// <remarks>
///     单独定义异常类型，是为了让调用方能区分「设置读坏了」和「数据库连不上」——
///     前者要报警并保留旧快照，后者是另一类故障。
/// </remarks>
public class OptionParseException(string key, string reason) : Exception($"设置项 {key} 解析失败：{reason}")
{
    /// <summary>
    ///     出问题的设置键
    /// </summary>
    public string Key { get; } = key;
}

/// <summary>
///     把 <c>infra_options</c> 里的字符串解析成强类型快照
/// </summary>
/// <remarks>
///     对应 new-api: model/option.go 的 <c>LoadOptionsFromDatabase</c> 与 <c>updateOptionMap</c>。
///     <para>
///         与上游的一处刻意差异：上游解析失败只打日志并保留零值，这里改为抛
///         <see cref="OptionParseException" />。倍率是扣费的输入，静默回落会在无人察觉的情况下扣错钱。
///     </para>
/// </remarks>
public static class OptionParser
{
    /// <summary>
    ///     解析全部设置
    /// </summary>
    /// <param name="rows">库里的键值对，键为设置名</param>
    /// <returns>不可变快照</returns>
    /// <exception cref="OptionParseException">某项的取值无法解析</exception>
    public static SiteOptions Parse(IReadOnlyDictionary<string, string> rows)
    {
        var ratio = new RatioOptions
        {
            ModelRatio = ParseDoubleMap(rows, "ModelRatio"),
            CompletionRatio = ParseDoubleMap(rows, "CompletionRatio"),
            ModelPrice = ParseDoubleMap(rows, "ModelPrice"),
            GroupRatio = ParseDoubleMap(rows, "GroupRatio"),
            GroupGroupRatio = ParseNestedDoubleMap(rows, "GroupGroupRatio")
        };

        // 分组倍率至少要有 default，否则每个请求都会走「分组不存在」分支
        if (!ratio.GroupRatio.ContainsKey("default")) ratio.GroupRatio["default"] = 1;

        var operation = new OperationOptions
        {
            SelfUseModeEnabled = ParseBool(rows, "SelfUseModeEnabled"),
            DemoSiteEnabled = ParseBool(rows, "DemoSiteEnabled")
        };

        return new SiteOptions { Ratio = ratio, Operation = operation };
    }

    /// <summary>
    ///     解析字符串到浮点数的映射
    /// </summary>
    /// <param name="rows">库里的键值对</param>
    /// <param name="key">设置键名</param>
    /// <returns>映射；库里没有该键时返回空映射</returns>
    private static Dictionary<string, double> ParseDoubleMap(IReadOnlyDictionary<string, string> rows, string key)
    {
        if (!rows.TryGetValue(key, out var raw) || string.IsNullOrWhiteSpace(raw))
            return new Dictionary<string, double>();

        try
        {
            return JsonSerializer.Deserialize<Dictionary<string, double>>(raw)
                   ?? new Dictionary<string, double>();
        }
        catch (JsonException exception)
        {
            throw new OptionParseException(key, exception.Message);
        }
    }

    /// <summary>
    ///     解析两层嵌套的映射，用于分组对分组倍率
    /// </summary>
    /// <param name="rows">库里的键值对</param>
    /// <param name="key">设置键名</param>
    /// <returns>嵌套映射；库里没有该键时返回空映射</returns>
    private static Dictionary<string, Dictionary<string, double>> ParseNestedDoubleMap(
        IReadOnlyDictionary<string, string> rows, string key)
    {
        if (!rows.TryGetValue(key, out var raw) || string.IsNullOrWhiteSpace(raw))
            return new Dictionary<string, Dictionary<string, double>>();

        try
        {
            return JsonSerializer.Deserialize<Dictionary<string, Dictionary<string, double>>>(raw)
                   ?? new Dictionary<string, Dictionary<string, double>>();
        }
        catch (JsonException exception)
        {
            throw new OptionParseException(key, exception.Message);
        }
    }

    /// <summary>
    ///     解析布尔开关
    /// </summary>
    /// <param name="rows">库里的键值对</param>
    /// <param name="key">设置键名</param>
    /// <returns>库里没有该键时返回 false</returns>
    /// <exception cref="OptionParseException">取值既不是 true 也不是 false</exception>
    private static bool ParseBool(IReadOnlyDictionary<string, string> rows, string key)
    {
        if (!rows.TryGetValue(key, out var raw) || string.IsNullOrWhiteSpace(raw))
            return false;

        if (bool.TryParse(raw.Trim(), out var value)) return value;

        throw new OptionParseException(key, $"取值 \"{raw}\" 不是合法布尔值");
    }
}
