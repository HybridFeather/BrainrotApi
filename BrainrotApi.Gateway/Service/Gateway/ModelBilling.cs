using BrainrotApi.Core.Setting;

namespace BrainrotApi.Gateway.Service.Gateway;

/// <summary>
///     模型计费配置的判定
/// </summary>
/// <remarks>
///     对应 new-api: relay/helper/price.go 的 <c>HasModelBillingConfig</c>。
///     上游还多两级判断（阶梯计费的表达式配置），那部分依赖 <c>billing_setting</c>，尚未迁移。
///     <para>
///         与上游的一处差异：上游的 <c>GetModelRatio</c> 在模型未配置时返回
///         「ok = 自用模式开关」，等于自用模式一开所有模型都算有配置。这里
///         <see cref="RatioOptions.GetModelRatio" /> 只回答「有没有真的配过」，
///         所以本方法的判断更严格；调用方仍然要先看自用模式开关再决定要不要筛。
///     </para>
/// </remarks>
public static class ModelBilling
{
    /// <summary>
    ///     判断某个模型是否配置了计费价格
    /// </summary>
    /// <param name="ratio">倍率设置</param>
    /// <param name="modelName">模型名</param>
    /// <returns>配置了按次单价或输入倍率之一返回 true</returns>
    public static bool HasBillingConfig(RatioOptions ratio, string modelName)
    {
        return ratio.GetModelPrice(modelName).Found || ratio.GetModelRatio(modelName).Configured;
    }
}
