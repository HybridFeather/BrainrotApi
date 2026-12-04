using System.Text.Json.Nodes;
using BrainrotApi.Core.Context;
using BrainrotApi.Core.Data.Repository.Gateway;
using BrainrotApi.Core.Setting;
using BrainrotApi.Core.Object.DataTransfer.Chat;
using BrainrotApi.Core.Object.DataTransfer.Model;
using Microsoft.Extensions.Logging;

namespace BrainrotApi.Gateway.Service.Gateway;

/// <summary>
/// /v1/models 的查询服务
/// </summary>
public class ModelsService(
    AbilityRepository abilityRepository,
    OptionService optionService,
    GatewayContext gatewayContext,
    ILogger<ModelsService> logger)
{
    /// <summary>
    /// 列出当前令牌可用的模型
    /// </summary>
    /// <returns>OpenAI 格式的模型列表</returns>
    public async Task<OpenAiModelListResponse> ModelsAsync()
    {
        var group = gatewayContext.UsingGroup;
        logger.LogDebug("列出模型：用户 {UserId} 分组 {Group}", gatewayContext.UserId, group);

        if (string.IsNullOrEmpty(group))
        {
            // 分组为空说明鉴权没写入上下文，属于接线问题，不该静默返回空列表
            throw new InvalidOperationException("请求上下文缺少分组信息，令牌鉴权可能未生效。");
        }

        var modelNames = await abilityRepository.GetEnabledModelsByGroupAsync(group);

        var options = optionService.Current;

        // 自用模式下不筛：自建自用时不必为每个模型都填价格
        if (!options.Operation.SelfUseModeEnabled)
        {
            var before = modelNames.Count;
            modelNames = modelNames.Where(name => ModelBilling.HasBillingConfig(options.Ratio, name)).ToList();

            if (before != modelNames.Count)
                logger.LogDebug("按计费配置过滤模型：{Before} → {After}", before, modelNames.Count);
        }

        return new OpenAiModelListResponse
        {
            Data = modelNames.Select(name => new OpenAiModel { Id = name }).ToList()
        };
    }
}
