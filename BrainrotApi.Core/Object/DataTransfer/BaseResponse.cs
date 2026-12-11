using System.Text.Json.Serialization;

namespace BrainrotApi.Core.Object.DataTransfer;

/// <summary>
/// 统一响应结构：code 为 0 表示成功，非 0 表示失败
/// 前端只按 code 判定业务结果，message 直接取来提示，data 是业务数据
///
/// 对应 new-api: common/gin.go:287-347
/// 与上游的差异：上游用 success 布尔表达成败，本项目改为 code 数字码。
/// 这是一处刻意的契约变更，不是遗漏。
/// </summary>
public record BaseResponse<T>
{
    /// <summary>
    /// 业务响应码：0 表示成功（默认值），非 0 表示失败
    /// 失败码目前统一为 1，细分错误码以后再定
    /// </summary>
    [JsonPropertyName("code")]
    public int Code { get; init; }

    /// <summary>
    /// 响应信息
    /// </summary>
    [JsonPropertyName("message")]
    public string Message { get; init; } = string.Empty;

    /// <summary>
    /// 响应数据
    /// </summary>
    [JsonPropertyName("data")]
    public T? Data { get; init; }
}

/// <summary>
/// 基础查询请求体
/// </summary>
public record BaseSearchRequestBody
{
    /// <summary>
    /// 页数
    /// </summary>
    [JsonPropertyName("page")]
    public int Page { get; init; } = 1;

    /// <summary>
    /// 每页个数
    /// </summary>
    [JsonPropertyName("pageSize")]
    public int PageSize { get; init; } = 10;
}

/// <summary>
/// 基础查询响应体
/// </summary>
public record BaseSearchResponseBody
{
    /// <summary>
    /// 查询结果数量
    /// </summary>
    [JsonPropertyName("count")]
    public int Count { get; init; }
}