using System.Text.Json.Nodes;
using SqlSugar;

namespace BrainrotApi.Core.Data.Entity.Gateway;

/// <summary>
///     异步任务表，存各平台（音乐、视频、图片等）提交出去的任务及其进度、结果与计费快照
/// </summary>
/// <remarks>
///     对应 new-api: model/task.go 的 <c>Task</c>。<c>Properties</c>、<c>TaskPrivateData</c>
///     等值对象不作为独立表，按 JSON 文本内嵌在各自的列里；<c>Username</c> 标了 <c>gorm:"-"</c>，
///     不是数据库列，因此不映射。
/// </remarks>
[SugarTable("gateway_tasks")]
public record TaskEntity
{
    /// <summary>
    ///     主键
    /// </summary>
    [SugarColumn(ColumnName = "id", IsPrimaryKey = true, IsIdentity = true)]
    public long Id { get; init; }

    /// <summary>
    ///     创建时间，Unix 秒
    /// </summary>
    [SugarColumn(ColumnName = "created_at", IsNullable = true)]
    public long CreatedAt { get; init; }

    /// <summary>
    ///     最后更新时间，Unix 秒
    /// </summary>
    [SugarColumn(ColumnName = "updated_at", IsNullable = true)]
    public long UpdatedAt { get; init; }

    /// <summary>
    ///     对外暴露的任务标识，提交时生成；上游另有自己的任务 id，存在私有数据里
    /// </summary>
    [SugarColumn(ColumnName = "task_id", Length = 191, IsNullable = true)]
    public string TaskId { get; init; } = string.Empty;

    /// <summary>
    ///     任务所属平台；任务插件模式下它就是插件标识
    /// </summary>
    [SugarColumn(ColumnName = "platform", Length = 30, IsNullable = true)]
    public string Platform { get; init; } = string.Empty;

    /// <summary>
    ///     发起任务的用户 id
    /// </summary>
    [SugarColumn(ColumnName = "user_id", IsNullable = true)]
    public int UserId { get; init; }

    /// <summary>
    ///     提交时使用的用户分组，用于事后修正计费
    /// </summary>
    [SugarColumn(ColumnName = "group", Length = 50, IsNullable = true)]
    public string Group { get; init; } = string.Empty;

    /// <summary>
    ///     提交任务所用的渠道 id
    /// </summary>
    [SugarColumn(ColumnName = "channel_id", IsNullable = true)]
    public int ChannelId { get; init; }

    /// <summary>
    ///     该任务预扣的额度，结算时按实际用量调整
    /// </summary>
    [SugarColumn(ColumnName = "quota", IsNullable = true)]
    public int Quota { get; init; }

    /// <summary>
    ///     任务类型，如 song、lyrics、description-mode
    /// </summary>
    [SugarColumn(ColumnName = "action", Length = 40, IsNullable = true)]
    public string Action { get; init; } = string.Empty;

    /// <summary>
    ///     任务状态：未开始、已提交、排队中、进行中、成功、失败
    /// </summary>
    [SugarColumn(ColumnName = "status", Length = 20, IsNullable = true)]
    public string Status { get; init; } = string.Empty;

    /// <summary>
    ///     失败原因；旧数据把成功结果的 URL 也存在这里
    /// </summary>
    [SugarColumn(ColumnName = "fail_reason", IsNullable = true)]
    public string FailReason { get; init; } = string.Empty;

    /// <summary>
    ///     提交时间，Unix 秒
    /// </summary>
    [SugarColumn(ColumnName = "submit_time", IsNullable = true)]
    public long SubmitTime { get; init; }

    /// <summary>
    ///     上游开始执行时间，Unix 秒
    /// </summary>
    [SugarColumn(ColumnName = "start_time", IsNullable = true)]
    public long StartTime { get; init; }

    /// <summary>
    ///     上游完成时间，Unix 秒
    /// </summary>
    [SugarColumn(ColumnName = "finish_time", IsNullable = true)]
    public long FinishTime { get; init; }

    /// <summary>
    ///     任务进度百分比文本，例如 50%
    /// </summary>
    [SugarColumn(ColumnName = "progress", Length = 20, IsNullable = true)]
    public string Progress { get; init; } = string.Empty;

    /// <summary>
    ///     任务属性快照，JSON 文本，含输入内容、上游模型名与原始模型名
    /// </summary>
    [SugarColumn(ColumnName = "properties", ColumnDataType = "json", IsJson = true, IsNullable = true)]
    public JsonObject Properties { get; init; } = new();

    /// <summary>
    ///     不对外返回的私有状态，JSON 文本，含上游密钥、上游任务 id、结果 URL 与计费上下文
    /// </summary>
    [SugarColumn(ColumnName = "private_data", ColumnDataType = "json", IsJson = true, IsNullable = true)]
    public JsonObject PrivateData { get; init; } = new();

    /// <summary>
    ///     上游返回的原始响应，JSON 文本；任务列表查询一般不加载这一列
    /// </summary>
    [SugarColumn(ColumnName = "data", ColumnDataType = "json", IsJson = true, IsNullable = true)]
    public JsonNode Data { get; init; } = new JsonObject();
}