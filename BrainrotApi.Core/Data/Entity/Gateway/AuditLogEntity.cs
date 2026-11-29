using System.Text.Json.Nodes;
using SqlSugar;

namespace BrainrotApi.Core.Data.Entity.Gateway;

/// <summary>
///     审计日志表，记录登录、安全、管理操作与访问令牌使用等事件
/// </summary>
/// <remarks>
///     对应 new-api: model/audit_log.go 的 <c>AuditLog</c>。物理表在 Go 侧属于 <c>gateway_</c> 前缀，
///     但读写方都是管理后台，因此按业务域归到 <c>Infra</c>。
///     只存请求元数据，不存 URL、查询串、凭证以及请求响应体；表的保留策略独立于消费日志，不参与其清理与 TTL。
/// </remarks>
[SugarTable("gateway_audit_logs")]
public record AuditLogEntity
{
    /// <summary>
    ///     主键
    /// </summary>
    [SugarColumn(ColumnName = "id", IsPrimaryKey = true, IsIdentity = true)]
    public int Id { get; init; }

    /// <summary>
    ///     事件唯一编号，与时间一起决定列表顺序，避免同秒事件顺序不定
    /// </summary>
    [SugarColumn(ColumnName = "event_id", Length = 64, IsNullable = true)]
    public string EventId { get; init; } = string.Empty;

    /// <summary>
    ///     事件归属的用户 id
    /// </summary>
    [SugarColumn(ColumnName = "user_id", IsNullable = true)]
    public int UserId { get; init; }

    /// <summary>
    ///     事件归属的用户名，写入时冗余存一份，检索时不必再关联用户表
    /// </summary>
    [SugarColumn(ColumnName = "username", Length = 64, IsNullable = true)]
    public string Username { get; init; } = string.Empty;

    /// <summary>
    ///     事件开始时的执行者角色，写入后不再变化；0 表示角色未知，仅超级管理员可见
    /// </summary>
    [SugarColumn(ColumnName = "actor_role", IsNullable = true)]
    public int ActorRole { get; init; }

    /// <summary>
    ///     事件时间，Unix 秒，也是列表的默认排序依据
    /// </summary>
    [SugarColumn(ColumnName = "created_at", IsNullable = true)]
    public long CreatedAt { get; init; }

    /// <summary>
    ///     事件分类：login、security、operation、access_token
    /// </summary>
    [SugarColumn(ColumnName = "category", Length = 24, IsNullable = true)]
    public string Category { get; init; } = string.Empty;

    /// <summary>
    ///     具体动作名，如 login、user.update、channel.delete
    /// </summary>
    [SugarColumn(ColumnName = "action", Length = 128, IsNullable = true)]
    public string Action { get; init; } = string.Empty;

    /// <summary>
    ///     令牌代次的指纹（令牌原文的 SHA-256），用来追溯是哪一代凭证发起的请求而不落库原文
    /// </summary>
    [SugarColumn(ColumnName = "token_ref", Length = 64, IsNullable = true)]
    public string TokenRef { get; init; } = string.Empty;

    /// <summary>
    ///     本次请求使用的认证方式：session 或 access_token
    /// </summary>
    [SugarColumn(ColumnName = "auth_method", Length = 24, IsNullable = true)]
    public string AuthMethod { get; init; } = string.Empty;

    /// <summary>
    ///     来源 IP
    /// </summary>
    [SugarColumn(ColumnName = "ip", Length = 64, IsNullable = true)]
    public string Ip { get; init; } = string.Empty;

    /// <summary>
    ///     来源 User-Agent，超长部分会按字符截断到 512 位
    /// </summary>
    [SugarColumn(ColumnName = "user_agent", Length = 512, IsNullable = true)]
    public string UserAgent { get; init; } = string.Empty;

    /// <summary>
    ///     HTTP 请求方法
    /// </summary>
    [SugarColumn(ColumnName = "method", Length = 16, IsNullable = true)]
    public string Method { get; init; } = string.Empty;

    /// <summary>
    ///     命中的路由模板，只保留模板本身，不含具体路径参数
    /// </summary>
    [SugarColumn(ColumnName = "route", Length = 255, IsNullable = true)]
    public string Route { get; init; } = string.Empty;

    /// <summary>
    ///     响应的 HTTP 状态码
    /// </summary>
    [SugarColumn(ColumnName = "status", IsNullable = true)]
    public int Status { get; init; }

    /// <summary>
    ///     本次事件是否成功
    /// </summary>
    [SugarColumn(ColumnName = "success", IsNullable = true)]
    public bool Success { get; init; }

    /// <summary>
    ///     请求 id，用于与消费日志、服务端日志串成一次请求
    /// </summary>
    [SugarColumn(ColumnName = "request_id", Length = 64, IsNullable = true)]
    public string RequestId { get; init; } = string.Empty;

    /// <summary>
    ///     补充的自由文本内容
    /// </summary>
    [SugarColumn(ColumnName = "content", ColumnDataType = "text", IsNullable = true)]
    public string Content { get; init; } = string.Empty;

    /// <summary>
    ///     结构化元数据，JSON 文本；返回前会按查看者权限裁掉管理员与超级管理员字段
    /// </summary>
    [SugarColumn(ColumnName = "other", ColumnDataType = "json", IsJson = true, IsNullable = true)]
    public JsonObject Other { get; init; } = new();
}