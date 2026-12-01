using System.Text.Json.Nodes;
using BrainrotApi.Core.Object.DataTransfer.Chat;
using BrainrotApi.Core.Object.DataTransfer.Model;
using BrainrotApi.Gateway.Service.Gateway;
using Microsoft.AspNetCore.Mvc;

namespace BrainrotApi.Gateway.Controller;

/// <summary>
///     /v1 面除对话补全外的全部转发入口
/// </summary>
/// <remarks>
///     对应 new-api: router/relay-router.go 的 <c>relayV1Router</c> 路由组。
///     完整路径 = 基类 <see cref="V1ControllerBase" /> 的 <c>/v1</c> + 这里 action 上的子路径，
///     所以每个 action 的模板拼起来就是它的 URL。
///     <para>
///         <c>/v1/chat/completions</c> 是当前唯一打通的主链路，单独留在 <see cref="ChatController" />。
///     </para>
///     <para>
///         <c>/v1</c> 面走上游契约：路径与方法照抄 OpenAI / Claude / Gemini，响应**不套**
///         <c>BaseResponse</c> 外壳，成功与错误的形状都跟上游走。
///         控制器只做路由与参数传递，业务在 Service。
///     </para>
///     <para>
///         演示阶段数据库未接线，<c>ModelsService</c> 依赖的仓储没有注册，所以模型相关的四个 action
///         用 <c>[FromServices]</c> 按请求取服务：只有 <c>/v1/models</c> 会失败，
///         其余端点不被一条未接线的路径拖死。数据库接线后可以把它们并回构造函数。
///     </para>
/// </remarks>
public class RelayController(
    AlphaService alphaService,
    AudioService audioService,
    CompletionsService completionsService,
    EditsService editsService,
    EmbeddingsService embeddingsService,
    EnginesService enginesService,
    FilesService filesService,
    FineTunesService fineTunesService,
    ImagesService imagesService,
    MessagesService messagesService,
    ModerationsService moderationsService,
    RealtimeService realtimeService,
    RerankService rerankService,
    ResponsesService responsesService,
    ToolsService toolsService) : V1ControllerBase
{
    /// <summary>
    ///     列出当前令牌可用的模型
    /// </summary>
    /// <param name="modelsService">模型查询服务</param>
    /// <returns>OpenAI 格式的模型列表</returns>
    [HttpGet]
    [Route("models")]
    public async Task<OpenAiModelListResponse> ModelsAsync([FromServices] ModelsService modelsService)
        => await modelsService.ModelsAsync();

    /// <summary>
    ///     查询单个模型的信息
    /// </summary>
    /// <param name="modelsService">模型查询服务</param>
    /// <param name="model">模型名</param>
    /// <returns>模型信息；当前尚未实现</returns>
    [HttpGet]
    [Route("models/{model}")]
    public async Task<OpenAiModel> ModelAsync([FromServices] ModelsService modelsService, string model)
        => await modelsService.ModelAsync(model);

    /// <summary>
    ///     Gemini 风格的模型转发入口
    /// </summary>
    /// <param name="modelsService">模型查询服务</param>
    /// <param name="request">上游格式请求体</param>
    /// <returns>上游格式响应；当前尚未实现</returns>
    [HttpPost]
    [Route("models/{*path}")]
    public async Task<JsonNode> RelayAsync([FromServices] ModelsService modelsService, JsonNode request)
        => await modelsService.RelayAsync(request);

    /// <summary>
    ///     删除模型
    /// </summary>
    /// <param name="modelsService">模型查询服务</param>
    /// <param name="model">模型名</param>
    /// <returns>上游格式响应；上游明确未实现</returns>
    [HttpDelete]
    [Route("models/{model}")]
    public async Task<JsonNode> DeleteModelAsync([FromServices] ModelsService modelsService, string model)
        => await modelsService.DeleteModelAsync(model);

    /// <summary>
    ///     文本向量化
    /// </summary>
    /// <param name="request">上游格式请求体</param>
    /// <returns>上游格式响应；当前尚未实现</returns>
    [HttpPost]
    [Route("embeddings")]
    public async Task<JsonNode> EmbeddingsAsync(JsonNode request)
        => await embeddingsService.EmbeddingsAsync(request);

    /// <summary>
    ///     文本补全，OpenAI 老版接口
    /// </summary>
    /// <param name="request">上游格式请求体</param>
    /// <returns>上游格式响应；当前尚未实现</returns>
    [HttpPost]
    [Route("completions")]
    public async Task<JsonNode> CompletionsAsync(JsonNode request)
        => await completionsService.CompletionsAsync(request);

    /// <summary>
    ///     文件列表
    /// </summary>
    /// <returns>上游格式响应；当前尚未实现</returns>
    [HttpGet]
    [Route("files")]
    public async Task<JsonNode> FilesAsync()
        => await filesService.GetAsync();

    /// <summary>
    ///     上传文件
    /// </summary>
    /// <param name="request">上游格式请求体</param>
    /// <returns>上游格式响应；当前尚未实现</returns>
    [HttpPost]
    [Route("files")]
    public async Task<JsonNode> CreateFileAsync(JsonNode request)
        => await filesService.CreateAsync(request);

    /// <summary>
    ///     删除文件
    /// </summary>
    /// <param name="id">文件标识</param>
    /// <returns>上游格式响应；当前尚未实现</returns>
    [HttpDelete]
    [Route("files/{id}")]
    public async Task<JsonNode> DeleteFileAsync(string id)
        => await filesService.DeleteAsync(id);

    /// <summary>
    ///     下载文件内容
    /// </summary>
    /// <param name="id">文件标识</param>
    /// <returns>上游格式响应；当前尚未实现</returns>
    [HttpGet]
    [Route("files/{id}/content")]
    public async Task<JsonNode> FileContentAsync(string id)
        => await filesService.ContentAsync(id);

    /// <summary>
    ///     音频转写
    /// </summary>
    /// <param name="request">上游格式请求体</param>
    /// <returns>上游格式响应；当前尚未实现</returns>
    [HttpPost]
    [Route("audio/transcriptions")]
    public async Task<JsonNode> AudioTranscriptionsAsync(JsonNode request)
        => await audioService.TranscriptionsAsync(request);

    /// <summary>
    ///     音频翻译
    /// </summary>
    /// <param name="request">上游格式请求体</param>
    /// <returns>上游格式响应；当前尚未实现</returns>
    [HttpPost]
    [Route("audio/translations")]
    public async Task<JsonNode> AudioTranslationsAsync(JsonNode request)
        => await audioService.TranslationsAsync(request);

    /// <summary>
    ///     语音合成
    /// </summary>
    /// <param name="request">上游格式请求体</param>
    /// <returns>上游格式响应；当前尚未实现</returns>
    [HttpPost]
    [Route("audio/speech")]
    public async Task<JsonNode> AudioSpeechAsync(JsonNode request)
        => await audioService.SpeechAsync(request);

    /// <summary>
    ///     独立联网搜索
    /// </summary>
    /// <param name="request">上游格式请求体</param>
    /// <returns>上游格式响应；当前尚未实现</returns>
    [HttpPost]
    [Route("alpha/search")]
    public async Task<JsonNode> AlphaSearchAsync(JsonNode request)
        => await alphaService.SearchAsync(request);

    /// <summary>
    ///     图片变体
    /// </summary>
    /// <param name="request">上游格式请求体</param>
    /// <returns>上游格式响应；当前尚未实现</returns>
    [HttpPost]
    [Route("images/variations")]
    public async Task<JsonNode> ImageVariationsAsync(JsonNode request)
        => await imagesService.VariationsAsync(request);

    /// <summary>
    ///     图片编辑
    /// </summary>
    /// <param name="request">上游格式请求体</param>
    /// <returns>上游格式响应；当前尚未实现</returns>
    [HttpPost]
    [Route("edits")]
    public async Task<JsonNode> EditsAsync(JsonNode request)
        => await editsService.EditsAsync(request);

    /// <summary>
    ///     Claude 消息接口
    /// </summary>
    /// <param name="request">上游格式请求体</param>
    /// <returns>上游格式响应；当前尚未实现</returns>
    [HttpPost]
    [Route("messages")]
    public async Task<JsonNode> MessagesAsync(JsonNode request)
        => await messagesService.MessagesAsync(request);

    /// <summary>
    ///     微调任务列表
    /// </summary>
    /// <returns>上游格式响应；当前尚未实现</returns>
    [HttpGet]
    [Route("fine-tunes")]
    public async Task<JsonNode> FineTunesAsync()
        => await fineTunesService.GetAsync();

    /// <summary>
    ///     创建微调任务
    /// </summary>
    /// <param name="request">上游格式请求体</param>
    /// <returns>上游格式响应；当前尚未实现</returns>
    [HttpPost]
    [Route("fine-tunes")]
    public async Task<JsonNode> CreateFineTuneAsync(JsonNode request)
        => await fineTunesService.CreateAsync(request);

    /// <summary>
    ///     查询微调任务
    /// </summary>
    /// <param name="id">任务标识</param>
    /// <returns>上游格式响应；当前尚未实现</returns>
    [HttpGet]
    [Route("fine-tunes/{id}")]
    public async Task<JsonNode> FineTuneInfoAsync(string id)
        => await fineTunesService.InfoAsync(id);

    /// <summary>
    ///     取消微调任务
    /// </summary>
    /// <param name="request">上游格式请求体</param>
    /// <returns>上游格式响应；当前尚未实现</returns>
    [HttpPost]
    [Route("fine-tunes/{id}/cancel")]
    public async Task<JsonNode> CancelFineTuneAsync(JsonNode request)
        => await fineTunesService.CancelAsync(request);

    /// <summary>
    ///     微调任务事件
    /// </summary>
    /// <param name="id">任务标识</param>
    /// <returns>上游格式响应；当前尚未实现</returns>
    [HttpGet]
    [Route("fine-tunes/{id}/events")]
    public async Task<JsonNode> FineTuneEventsAsync(string id)
        => await fineTunesService.EventsAsync(id);

    /// <summary>
    ///     DeepSeek 风格的搜索工具
    /// </summary>
    /// <param name="request">上游格式请求体</param>
    /// <returns>上游格式响应；当前尚未实现</returns>
    [HttpPost]
    [Route("tools/search")]
    public async Task<JsonNode> ToolSearchAsync(JsonNode request)
        => await toolsService.SearchAsync(request);

    /// <summary>
    ///     DeepSeek 风格的抓取工具
    /// </summary>
    /// <param name="request">上游格式请求体</param>
    /// <returns>上游格式响应；当前尚未实现</returns>
    [HttpPost]
    [Route("tools/fetch")]
    public async Task<JsonNode> ToolFetchAsync(JsonNode request)
        => await toolsService.FetchAsync(request);

    /// <summary>
    ///     Responses 协议的 WebSocket 入口
    /// </summary>
    /// <returns>上游格式响应；当前尚未实现</returns>
    [HttpGet]
    [Route("responses")]
    public async Task<JsonNode> ResponsesAsync()
        => await responsesService.ResponsesAsync();

    /// <summary>
    ///     Responses 压缩
    /// </summary>
    /// <param name="request">上游格式请求体</param>
    /// <returns>上游格式响应；当前尚未实现</returns>
    [HttpPost]
    [Route("responses/compact")]
    public async Task<JsonNode> CompactResponseAsync(JsonNode request)
        => await responsesService.CompactAsync(request);

    /// <summary>
    ///     重排序
    /// </summary>
    /// <param name="request">上游格式请求体</param>
    /// <returns>上游格式响应；当前尚未实现</returns>
    [HttpPost]
    [Route("rerank")]
    public async Task<JsonNode> RerankAsync(JsonNode request)
        => await rerankService.RerankAsync(request);

    /// <summary>
    ///     实时语音对话的 WebSocket 入口
    /// </summary>
    /// <returns>上游格式响应；当前尚未实现</returns>
    [HttpGet]
    [Route("realtime")]
    public async Task<JsonNode> RealtimeAsync()
        => await realtimeService.RealtimeAsync();

    /// <summary>
    ///     内容审核
    /// </summary>
    /// <param name="request">上游格式请求体</param>
    /// <returns>上游格式响应；当前尚未实现</returns>
    [HttpPost]
    [Route("moderations")]
    public async Task<JsonNode> ModerationsAsync(JsonNode request)
        => await moderationsService.ModerationsAsync(request);

    /// <summary>
    ///     Gemini 风格的向量化
    /// </summary>
    /// <param name="request">上游格式请求体</param>
    /// <returns>上游格式响应；当前尚未实现</returns>
    [HttpPost]
    [Route("engines/{model}/embeddings")]
    public async Task<JsonNode> EnginesEmbeddingsAsync(JsonNode request)
        => await enginesService.EmbeddingsAsync(request);
}
