using System.Collections.Frozen;

namespace BrainrotApi.Core.Setting;

/// <summary>
/// 全站设置的一次性快照
/// </summary>
public record SiteOptions
{
    /// <summary>
    /// 计费倍率
    /// </summary>
    public RatioOptions Ratio { get; init; } = new();

    /// <summary>
    /// 运营开关
    /// </summary>
    public OperationOptions Operation { get; init; } = new();

    /// <summary>
    /// 库里没有任何设置时使用的快照
    /// </summary>
    public static SiteOptions Default { get; } = new()
    {
        Ratio = new RatioOptions
        {
            GroupRatio = new Dictionary<string, double> { ["default"] = 1 }.ToFrozenDictionary()
        }
    };
}
