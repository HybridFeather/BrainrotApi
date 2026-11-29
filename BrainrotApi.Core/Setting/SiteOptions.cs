using System.Collections.Frozen;

namespace BrainrotApi.Core.Setting;

/// <summary>
///     全站设置的一次性快照
/// </summary>
/// <remarks>
///     对应 new-api: <c>common.OptionMap</c> 的强类型版本。
///     <para>
///         快照不可变，更新时整份替换而不是原地改属性，读者永远看不到「改了一半」的状态。
///         替换动作在 <see cref="OptionService.ReloadAsync" /> 里，只有一行赋值。
///     </para>
/// </remarks>
public record SiteOptions
{
    /// <summary>
    ///     计费倍率
    /// </summary>
    public RatioOptions Ratio { get; init; } = new();

    /// <summary>
    ///     运营开关
    /// </summary>
    public OperationOptions Operation { get; init; } = new();

    /// <summary>
    ///     库里没有任何设置时使用的快照
    /// </summary>
    /// <remarks>
    ///     分组倍率必须带上 <c>default</c>，否则所有请求都会按「分组不存在」处理。
    /// </remarks>
    public static SiteOptions Default { get; } = new()
    {
        Ratio = new RatioOptions
        {
            GroupRatio = new Dictionary<string, double> { ["default"] = 1 }.ToFrozenDictionary()
        }
    };
}
