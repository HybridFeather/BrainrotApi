using System.Text.Json.Nodes;
using BrainrotApi.Core.Object.DataTransfer.Model;
using Microsoft.AspNetCore.Mvc;

namespace BrainrotApi.Gateway.Controller;

/// <summary>
///  /v1 面尚未实现的转发入口
/// </summary>
public class NotImplementedController : V1ControllerBase
{
    #region 模型

    /// <summary>
    ///     查询单个模型的信息
    /// </summary>
    /// <param name="model">模型名</param>
    /// <returns>永不返回</returns>
    /// <exception cref="NotImplementedException">尚未实现</exception>
    [HttpGet]
    [Route("models/{model}")]
    public Task<OpenAiModel> ModelAsync(string model)
        => throw new NotImplementedException("GET /v1/models/{model} 尚未实现。");

    /// <summary>
    ///     Gemini 风格的模型转发入口
    /// </summary>
    /// <param name="request">上游格式请求体</param>
    /// <returns>永不返回</returns>
    /// <exception cref="NotImplementedException">尚未实现</exception>
    [HttpPost]
    [Route("models/{*path}")]
    public Task<JsonNode> RelayAsync(JsonNode request)
        => throw new NotImplementedException("POST /v1/models/{path} 尚未实现。");

    /// <summary>
    ///     删除模型
    /// </summary>
    /// <param name="model">模型名</param>
    /// <returns>永不返回</returns>
    /// <remarks>
    ///     <b>按设计不由网关实现</b>：删的是上游账号下的资源，网关没有也不该有那个权限。
    /// </remarks>
    /// <exception cref="NotImplementedException">按设计不实现</exception>
    [HttpDelete]
    [Route("models/{model}")]
    public Task<JsonNode> DeleteModelAsync(string model)
        => throw new NotImplementedException("DELETE /v1/models/{model} 按设计不由网关实现。");

    #endregion

    #region 文本

    /// <summary>
    ///     文本向量化
    /// </summary>
    /// <param name="request">上游格式请求体</param>
    /// <returns>永不返回</returns>
    /// <exception cref="NotImplementedException">尚未实现</exception>
    [HttpPost]
    [Route("embeddings")]
    public Task<JsonNode> EmbeddingsAsync(JsonNode request)
        => throw new NotImplementedException("POST /v1/embeddings 尚未实现。");

    /// <summary>
    ///     Gemini 风格的向量化
    /// </summary>
    /// <param name="request">上游格式请求体</param>
    /// <returns>永不返回</returns>
    /// <exception cref="NotImplementedException">尚未实现</exception>
    [HttpPost]
    [Route("engines/{model}/embeddings")]
    public Task<JsonNode> EnginesEmbeddingsAsync(JsonNode request)
        => throw new NotImplementedException("POST /v1/engines/{model}/embeddings 尚未实现。");

    /// <summary>
    ///     文本补全，OpenAI 老版接口
    /// </summary>
    /// <param name="request">上游格式请求体</param>
    /// <returns>永不返回</returns>
    /// <exception cref="NotImplementedException">尚未实现</exception>
    [HttpPost]
    [Route("completions")]
    public Task<JsonNode> CompletionsAsync(JsonNode request)
        => throw new NotImplementedException("POST /v1/completions 尚未实现。");

    /// <summary>
    ///     Claude 消息接口
    /// </summary>
    /// <param name="request">上游格式请求体</param>
    /// <returns>永不返回</returns>
    /// <exception cref="NotImplementedException">尚未实现</exception>
    [HttpPost]
    [Route("messages")]
    public Task<JsonNode> MessagesAsync(JsonNode request)
        => throw new NotImplementedException("POST /v1/messages 尚未实现。");

    /// <summary>
    ///     内容审核
    /// </summary>
    /// <param name="request">上游格式请求体</param>
    /// <returns>永不返回</returns>
    /// <exception cref="NotImplementedException">尚未实现</exception>
    [HttpPost]
    [Route("moderations")]
    public Task<JsonNode> ModerationsAsync(JsonNode request)
        => throw new NotImplementedException("POST /v1/moderations 尚未实现。");

    /// <summary>
    ///     重排序
    /// </summary>
    /// <param name="request">上游格式请求体</param>
    /// <returns>永不返回</returns>
    /// <exception cref="NotImplementedException">尚未实现</exception>
    [HttpPost]
    [Route("rerank")]
    public Task<JsonNode> RerankAsync(JsonNode request)
        => throw new NotImplementedException("POST /v1/rerank 尚未实现。");

    #endregion

    #region Responses

    /// <summary>
    ///     Responses 协议的 WebSocket 入口
    /// </summary>
    /// <returns>永不返回</returns>
    /// <exception cref="NotImplementedException">尚未实现</exception>
    [HttpGet]
    [Route("responses")]
    public Task<JsonNode> ResponsesAsync()
        => throw new NotImplementedException("GET /v1/responses 尚未实现。");

    /// <summary>
    ///     Responses 压缩
    /// </summary>
    /// <param name="request">上游格式请求体</param>
    /// <returns>永不返回</returns>
    /// <exception cref="NotImplementedException">尚未实现</exception>
    [HttpPost]
    [Route("responses/compact")]
    public Task<JsonNode> CompactResponseAsync(JsonNode request)
        => throw new NotImplementedException("POST /v1/responses/compact 尚未实现。");

    #endregion

    #region 图片与音频

    /// <summary>
    ///     图片变体
    /// </summary>
    /// <param name="request">上游格式请求体</param>
    /// <returns>永不返回</returns>
    /// <remarks>
    ///     <b>按设计不由网关实现</b>：仅 DALL-E 2 支持，渠道覆盖近零。
    ///     <c>images/generations</c> 与 <c>images/edits</c> 另有实现路径。
    /// </remarks>
    /// <exception cref="NotImplementedException">按设计不实现</exception>
    [HttpPost]
    [Route("images/variations")]
    public Task<JsonNode> ImageVariationsAsync(JsonNode request)
        => throw new NotImplementedException("POST /v1/images/variations 按设计不由网关实现。");

    /// <summary>
    ///     图片编辑
    /// </summary>
    /// <param name="request">上游格式请求体</param>
    /// <returns>永不返回</returns>
    /// <exception cref="NotImplementedException">尚未实现</exception>
    [HttpPost]
    [Route("edits")]
    public Task<JsonNode> EditsAsync(JsonNode request)
        => throw new NotImplementedException("POST /v1/edits 尚未实现。");

    /// <summary>
    ///     音频转写
    /// </summary>
    /// <param name="request">上游格式请求体</param>
    /// <returns>永不返回</returns>
    /// <exception cref="NotImplementedException">尚未实现</exception>
    [HttpPost]
    [Route("audio/transcriptions")]
    public Task<JsonNode> AudioTranscriptionsAsync(JsonNode request)
        => throw new NotImplementedException("POST /v1/audio/transcriptions 尚未实现。");

    /// <summary>
    ///     音频翻译
    /// </summary>
    /// <param name="request">上游格式请求体</param>
    /// <returns>永不返回</returns>
    /// <exception cref="NotImplementedException">尚未实现</exception>
    [HttpPost]
    [Route("audio/translations")]
    public Task<JsonNode> AudioTranslationsAsync(JsonNode request)
        => throw new NotImplementedException("POST /v1/audio/translations 尚未实现。");

    /// <summary>
    ///     语音合成
    /// </summary>
    /// <param name="request">上游格式请求体</param>
    /// <returns>永不返回</returns>
    /// <exception cref="NotImplementedException">尚未实现</exception>
    [HttpPost]
    [Route("audio/speech")]
    public Task<JsonNode> AudioSpeechAsync(JsonNode request)
        => throw new NotImplementedException("POST /v1/audio/speech 尚未实现。");

    /// <summary>
    ///     实时语音对话的 WebSocket 入口
    /// </summary>
    /// <returns>永不返回</returns>
    /// <exception cref="NotImplementedException">尚未实现</exception>
    [HttpGet]
    [Route("realtime")]
    public Task<JsonNode> RealtimeAsync()
        => throw new NotImplementedException("GET /v1/realtime 尚未实现。");

    #endregion

    #region 文件

    /// <summary>
    ///     文件列表
    /// </summary>
    /// <returns>永不返回</returns>
    /// <remarks>
    ///     <b>按设计不由网关实现</b>：文件属于上游账号下的资源，
    ///     网关要支持就得自己存文件并维护跨渠道 id 映射，是一整套对象存储。
    /// </remarks>
    /// <exception cref="NotImplementedException">按设计不实现</exception>
    [HttpGet]
    [Route("files")]
    public Task<JsonNode> FilesAsync()
        => throw new NotImplementedException("GET /v1/files 按设计不由网关实现。");

    /// <summary>
    ///     上传文件
    /// </summary>
    /// <param name="request">上游格式请求体</param>
    /// <returns>永不返回</returns>
    /// <remarks>
    ///     <b>按设计不由网关实现</b>：上传必须发生在选渠道之前，
    ///     而渠道是按模型名在后续请求里才定的，两者无法在同一时刻确定。
    /// </remarks>
    /// <exception cref="NotImplementedException">按设计不实现</exception>
    [HttpPost]
    [Route("files")]
    public Task<JsonNode> CreateFileAsync(JsonNode request)
        => throw new NotImplementedException("POST /v1/files 按设计不由网关实现。");

    /// <summary>
    ///     删除文件
    /// </summary>
    /// <param name="id">文件标识</param>
    /// <returns>永不返回</returns>
    /// <exception cref="NotImplementedException">按设计不实现</exception>
    [HttpDelete]
    [Route("files/{id}")]
    public Task<JsonNode> DeleteFileAsync(string id)
        => throw new NotImplementedException("DELETE /v1/files/{id} 按设计不由网关实现。");

    /// <summary>
    ///     下载文件内容
    /// </summary>
    /// <param name="id">文件标识</param>
    /// <returns>永不返回</returns>
    /// <exception cref="NotImplementedException">按设计不实现</exception>
    [HttpGet]
    [Route("files/{id}/content")]
    public Task<JsonNode> FileContentAsync(string id)
        => throw new NotImplementedException("GET /v1/files/{id}/content 按设计不由网关实现。");

    #endregion

    #region 微调

    /// <summary>
    ///     微调任务列表
    /// </summary>
    /// <returns>永不返回</returns>
    /// <remarks>
    ///     <b>按设计不由网关实现</b>：小时级异步任务，需要任务表与轮询；
    ///     且官方已用 <c>/v1/fine_tuning/jobs</c> 取代这组旧路径。
    /// </remarks>
    /// <exception cref="NotImplementedException">按设计不实现</exception>
    [HttpGet]
    [Route("fine-tunes")]
    public Task<JsonNode> FineTunesAsync()
        => throw new NotImplementedException("GET /v1/fine-tunes 按设计不由网关实现。");

    /// <summary>
    ///     创建微调任务
    /// </summary>
    /// <param name="request">上游格式请求体</param>
    /// <returns>永不返回</returns>
    /// <exception cref="NotImplementedException">按设计不实现</exception>
    [HttpPost]
    [Route("fine-tunes")]
    public Task<JsonNode> CreateFineTuneAsync(JsonNode request)
        => throw new NotImplementedException("POST /v1/fine-tunes 按设计不由网关实现。");

    /// <summary>
    ///     查询微调任务
    /// </summary>
    /// <param name="id">任务标识</param>
    /// <returns>永不返回</returns>
    /// <exception cref="NotImplementedException">按设计不实现</exception>
    [HttpGet]
    [Route("fine-tunes/{id}")]
    public Task<JsonNode> FineTuneInfoAsync(string id)
        => throw new NotImplementedException("GET /v1/fine-tunes/{id} 按设计不由网关实现。");

    /// <summary>
    ///     取消微调任务
    /// </summary>
    /// <param name="request">上游格式请求体</param>
    /// <returns>永不返回</returns>
    /// <exception cref="NotImplementedException">按设计不实现</exception>
    [HttpPost]
    [Route("fine-tunes/{id}/cancel")]
    public Task<JsonNode> CancelFineTuneAsync(JsonNode request)
        => throw new NotImplementedException("POST /v1/fine-tunes/{id}/cancel 按设计不由网关实现。");

    /// <summary>
    ///     微调任务事件
    /// </summary>
    /// <param name="id">任务标识</param>
    /// <returns>永不返回</returns>
    /// <exception cref="NotImplementedException">按设计不实现</exception>
    [HttpGet]
    [Route("fine-tunes/{id}/events")]
    public Task<JsonNode> FineTuneEventsAsync(string id)
        => throw new NotImplementedException("GET /v1/fine-tunes/{id}/events 按设计不由网关实现。");

    #endregion

    #region 工具与搜索

    /// <summary>
    ///     独立联网搜索
    /// </summary>
    /// <param name="request">上游格式请求体</param>
    /// <returns>永不返回</returns>
    /// <exception cref="NotImplementedException">尚未实现</exception>
    [HttpPost]
    [Route("alpha/search")]
    public Task<JsonNode> AlphaSearchAsync(JsonNode request)
        => throw new NotImplementedException("POST /v1/alpha/search 尚未实现。");

    /// <summary>
    ///     DeepSeek 风格的搜索工具
    /// </summary>
    /// <param name="request">上游格式请求体</param>
    /// <returns>永不返回</returns>
    /// <exception cref="NotImplementedException">尚未实现</exception>
    [HttpPost]
    [Route("tools/search")]
    public Task<JsonNode> ToolSearchAsync(JsonNode request)
        => throw new NotImplementedException("POST /v1/tools/search 尚未实现。");

    /// <summary>
    ///     DeepSeek 风格的抓取工具
    /// </summary>
    /// <param name="request">上游格式请求体</param>
    /// <returns>永不返回</returns>
    /// <exception cref="NotImplementedException">尚未实现</exception>
    [HttpPost]
    [Route("tools/fetch")]
    public Task<JsonNode> ToolFetchAsync(JsonNode request)
        => throw new NotImplementedException("POST /v1/tools/fetch 尚未实现。");

    #endregion
}
