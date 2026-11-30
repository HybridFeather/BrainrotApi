using System.Text.Json.Nodes;
using BrainrotApi.Core.Context;
using BrainrotApi.Core.Data.Repository.Gateway;
using BrainrotApi.Core.Setting;
using BrainrotApi.Core.Object.DataTransfer.Chat;
using BrainrotApi.Core.Object.DataTransfer.Model;
using Microsoft.Extensions.Logging;

namespace BrainrotApi.Gateway.Service.Gateway;

/// <summary>
///     /v1/models 的查询服务
/// </summary>
/// <remarks>
///     对应 new-api: controller/model.go 的 <c>ListModels</c> 与 <c>RetrieveModel</c>。
///     核心是一条 SQL 加一道过滤：按当前分组取出启用渠道提供的去重模型名，
///     再按是否配置了计费价格筛掉一批。
///     <para>
///         尚未实现：令牌的模型白名单（依赖令牌 <c>model_limits</c> 解析）、
///         按渠道类型推导 <c>owned_by</c>、Anthropic 与 Gemini 两种响应格式。
///     </para>
/// </remarks>
public class ModelsService(
    AbilityRepository abilityRepository,
    OptionService optionService,
    GatewayContext gatewayContext,
    ILogger<ModelsService> logger)
{
    /// <summary>
    ///     列出当前令牌可用的模型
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

    /// <summary>
    ///     查询单个模型
    /// </summary>
    /// <param name="model">模型名</param>
    /// <returns>模型信息</returns>
    /// <exception cref="NotSupportedException">尚未实现</exception>
    public Task<OpenAiModel> ModelAsync(string model)
        => throw new NotSupportedException("查询单个模型尚未实现。");

    /// <summary>
    ///     Gemini 风格的模型转发入口
    /// </summary>
    /// <param name="request">上游格式请求体</param>
    /// <returns>上游格式响应</returns>
    /// <exception cref="NotSupportedException">尚未实现</exception>
    public Task<JsonNode> RelayAsync(JsonNode request)
        => throw new NotSupportedException("Gemini 风格的模型转发尚未实现。");

    /// <summary>
    ///     删除模型
    /// </summary>
    /// <param name="model">模型名</param>
    /// <returns>上游格式响应</returns>
    /// <exception cref="NotSupportedException">上游明确未实现</exception>
    public Task<JsonNode> DeleteModelAsync(string model)
        => throw new NotSupportedException("删除模型上游未实现。");
}
