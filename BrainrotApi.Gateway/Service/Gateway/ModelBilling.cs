using BrainrotApi.Core.Setting;

namespace BrainrotApi.Gateway.Service.Gateway;

/// <summary>
/// 模型计费配置的判定
/// </summary>
public static class ModelBilling
{
    /// <summary>
    /// 判断某个模型是否配置了计费价格
    /// </summary>
    /// <param name="ratio">倍率设置</param>
    /// <param name="modelName">模型名</param>
    /// <returns>配置了按次单价或输入倍率之一返回 true</returns>
    public static bool HasBillingConfig(RatioOptions ratio, string modelName)
    {
        return ratio.GetModelPrice(modelName).Found || ratio.GetModelRatio(modelName).Configured;
    }
}
