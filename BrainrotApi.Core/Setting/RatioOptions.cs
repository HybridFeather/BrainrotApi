using System.Collections.Frozen;

namespace BrainrotApi.Core.Setting;

/// <summary>
/// 计费倍率相关的设置
/// </summary>
public record RatioOptions
{
    /// <summary>
    /// 模型输入倍率，键是模型名
    /// </summary>
    public IReadOnlyDictionary<string, double> ModelRatio { get; init; } =
        FrozenDictionary<string, double>.Empty;

    /// <summary>
    /// 模型输出（补全）倍率，键是模型名
    /// </summary>
    public IReadOnlyDictionary<string, double> CompletionRatio { get; init; } =
        FrozenDictionary<string, double>.Empty;

    /// <summary>
    /// 按次计价的模型单价，键是模型名；命中这里的模型不按 token 计费
    /// </summary>
    public IReadOnlyDictionary<string, double> ModelPrice { get; init; } =
        FrozenDictionary<string, double>.Empty;

    /// <summary>
    /// 分组倍率，键是分组名
    /// </summary>
    public IReadOnlyDictionary<string, double> GroupRatio { get; init; } =
        FrozenDictionary<string, double>.Empty;

    /// <summary>
    /// 分组对分组的倍率：用户分组 → 使用分组 → 倍率；命中时优先于 <see cref="GroupRatio" />
    /// </summary>
    public IReadOnlyDictionary<string, IReadOnlyDictionary<string, double>> GroupGroupRatio { get; init; } =
        FrozenDictionary<string, IReadOnlyDictionary<string, double>>.Empty;

    /// <summary>
    /// 模型未配置倍率时使用的兜底值
    /// </summary>
    public const double UnknownModelRatio = 37.5;

    /// <summary>
    /// 查询模型的输入倍率
    /// </summary>
    /// <param name="modelName">模型名</param>
    /// <returns>倍率，以及该模型是否真的配置过</returns>
    public (double Ratio, bool Configured) GetModelRatio(string modelName)
    {
        return ModelRatio.TryGetValue(modelName, out var ratio)
            ? (ratio, true)
            : (UnknownModelRatio, false);
    }

    /// <summary>
    /// 查询模型的输出倍率
    /// </summary>
    /// <param name="modelName">模型名</param>
    /// <returns>倍率；未配置时返回 1</returns>
    public double GetCompletionRatio(string modelName)
    {
        return CompletionRatio.TryGetValue(modelName, out var ratio) ? ratio : 1;
    }

    /// <summary>
    /// 查询分组倍率
    /// </summary>
    /// <param name="group">分组名</param>
    /// <returns>倍率；未配置时返回 1</returns>
    public double GetGroupRatio(string group)
    {
        return GroupRatio.TryGetValue(group, out var ratio) ? ratio : 1;
    }

    /// <summary>
    /// 查询分组对分组的倍率
    /// </summary>
    /// <param name="userGroup">用户所属分组</param>
    /// <param name="usingGroup">本次请求使用的分组</param>
    /// <returns>命中时返回倍率，未命中返回 false</returns>
    public (double Ratio, bool Found) GetGroupGroupRatio(string userGroup, string usingGroup)
    {
        if (!GroupGroupRatio.TryGetValue(userGroup, out var inner)) return (0, false);
        return inner.TryGetValue(usingGroup, out var ratio) ? (ratio, true) : (0, false);
    }

    /// <summary>
    /// 查询模型的按次单价
    /// </summary>
    /// <param name="modelName">模型名</param>
    /// <returns>单价，以及该模型是否按次计价</returns>
    public (double Price, bool Found) GetModelPrice(string modelName)
    {
        return ModelPrice.TryGetValue(modelName, out var price) ? (price, true) : (0, false);
    }

    /// <summary>
    /// 判断某个分组是否在倍率表里配置过
    /// </summary>
    /// <param name="group">分组名</param>
    /// <returns>配置过返回 true</returns>
    public bool ContainsGroupRatio(string group) => GroupRatio.ContainsKey(group);
}
