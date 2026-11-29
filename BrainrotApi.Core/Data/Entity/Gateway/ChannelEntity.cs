using System.Text.Json.Nodes;
using SqlSugar;

namespace BrainrotApi.Core.Data.Entity.Gateway;

/// <summary>
///     渠道表，保存每个上游供应商接入点的密钥、地址、分组与模型清单
/// </summary>
/// <remarks>
///     对应 new-api: model/channel.go 的 <c>Channel</c>。
///     Go 里标了 <c>gorm:"-"</c> 的 <c>Keys</c> 与 <c>BalanceDetail</c> 是运行时缓存，不是表列，未映射。
/// </remarks>
[SugarTable("gateway_channels")]
public class ChannelEntity
{
    /// <summary>
    ///     主键
    /// </summary>
    [SugarColumn(ColumnName = "id", IsPrimaryKey = true, IsIdentity = true)]
    public int Id { get; init; }

    /// <summary>
    ///     渠道类型编号，决定使用哪家供应商的协议实现
    /// </summary>
    [SugarColumn(ColumnName = "type", IsNullable = true)]
    public int Type { get; init; }

    /// <summary>
    ///     上游密钥；多 Key 模式下是换行分隔的多个密钥或 JSON 数组文本
    /// </summary>
    [SugarColumn(ColumnName = "key", IsNullable = false)]
    public string Key { get; init; } = string.Empty;

    /// <summary>
    ///     OpenAI 组织标识，转发时作为 OpenAI-Organization 请求头发送
    /// </summary>
    [SugarColumn(ColumnName = "openai_organization", IsNullable = true)]
    public string OpenAIOrganization { get; init; } = string.Empty;

    /// <summary>
    ///     连通性测试使用的模型名
    /// </summary>
    [SugarColumn(ColumnName = "test_model", IsNullable = true)]
    public string TestModel { get; init; } = string.Empty;

    /// <summary>
    ///     渠道状态：1 启用、2 手动禁用、3 因失败自动禁用
    /// </summary>
    [SugarColumn(ColumnName = "status", IsNullable = true)]
    public int Status { get; init; }

    /// <summary>
    ///     渠道名称，管理界面展示用
    /// </summary>
    [SugarColumn(ColumnName = "name", IsNullable = true)]
    public string Name { get; init; } = string.Empty;

    /// <summary>
    ///     负载均衡权重，同一优先级内权重越大越容易被选中
    /// </summary>
    [SugarColumn(ColumnName = "weight", IsNullable = true)]
    public int? Weight { get; init; }

    /// <summary>
    ///     创建时间，Unix 秒
    /// </summary>
    [SugarColumn(ColumnName = "created_time", IsNullable = true)]
    public long CreatedTime { get; init; }

    /// <summary>
    ///     最近一次连通性测试时间，Unix 秒
    /// </summary>
    [SugarColumn(ColumnName = "test_time", IsNullable = true)]
    public long TestTime { get; init; }

    /// <summary>
    ///     最近一次连通性测试的响应耗时，单位毫秒
    /// </summary>
    [SugarColumn(ColumnName = "response_time", IsNullable = true)]
    public int ResponseTime { get; init; }

    /// <summary>
    ///     上游接口地址，为空时回退到该渠道类型的内置默认地址
    /// </summary>
    [SugarColumn(ColumnName = "base_url", IsNullable = true)]
    public string BaseURL { get; init; } = string.Empty;

    /// <summary>
    ///     附加信息，JSON 文本
    /// </summary>
    [SugarColumn(ColumnName = "other", IsNullable = true)]
    public string Other { get; init; } = string.Empty;

    /// <summary>
    ///     上游账户余额，单位美元
    /// </summary>
    [SugarColumn(ColumnName = "balance", IsNullable = true)]
    public double Balance { get; init; }

    /// <summary>
    ///     余额最近更新时间，Unix 秒
    /// </summary>
    [SugarColumn(ColumnName = "balance_updated_time", IsNullable = true)]
    public long BalanceUpdatedTime { get; init; }

    /// <summary>
    ///     渠道支持的模型清单，逗号分隔
    /// </summary>
    [SugarColumn(ColumnName = "models", IsNullable = true)]
    public string Models { get; init; } = string.Empty;

    /// <summary>
    ///     可用分组，逗号分隔，决定哪些用户分组能路由到本渠道
    /// </summary>
    [SugarColumn(ColumnName = "group", Length = 64, IsNullable = true)]
    public string Group { get; init; } = string.Empty;

    /// <summary>
    ///     本渠道累计消耗的额度
    /// </summary>
    [SugarColumn(ColumnName = "used_quota", IsNullable = true)]
    public long UsedQuota { get; init; }

    /// <summary>
    ///     模型重定向映射，JSON 文本，把请求里的模型名换成上游实际模型名
    /// </summary>
    [SugarColumn(ColumnName = "model_mapping", ColumnDataType = "text", IsNullable = true)]
    public string ModelMapping { get; init; } = string.Empty;

    /// <summary>
    ///     上游状态码到本地状态码的映射，JSON 文本
    /// </summary>
    [SugarColumn(ColumnName = "status_code_mapping", Length = 1024, IsNullable = true)]
    public string StatusCodeMapping { get; init; } = string.Empty;

    /// <summary>
    ///     路由优先级，数值越大越优先被选中
    /// </summary>
    [SugarColumn(ColumnName = "priority", IsNullable = true)]
    public long? Priority { get; init; }

    /// <summary>
    ///     是否允许在上游失败后自动禁用本渠道：1 允许、0 不允许
    /// </summary>
    [SugarColumn(ColumnName = "auto_ban", IsNullable = true)]
    public int? AutoBan { get; init; }

    /// <summary>
    ///     运行时状态信息，JSON 文本，记录禁用原因与禁用时间
    /// </summary>
    [SugarColumn(ColumnName = "other_info", IsNullable = true)]
    public string OtherInfo { get; init; } = string.Empty;

    /// <summary>
    ///     渠道标签，用于按标签批量启停与编辑
    /// </summary>
    [SugarColumn(ColumnName = "tag", IsNullable = true)]
    public string Tag { get; init; } = string.Empty;

    /// <summary>
    ///     渠道额外设置，JSON 文本，含代理、密钥等转发参数
    /// </summary>
    [SugarColumn(ColumnName = "setting", ColumnDataType = "text", IsNullable = true)]
    public string Setting { get; init; } = string.Empty;

    /// <summary>
    ///     请求参数覆盖规则，JSON 文本
    /// </summary>
    [SugarColumn(ColumnName = "param_override", ColumnDataType = "text", IsNullable = true)]
    public string ParamOverride { get; init; } = string.Empty;

    /// <summary>
    ///     请求头覆盖规则，JSON 文本
    /// </summary>
    [SugarColumn(ColumnName = "header_override", ColumnDataType = "text", IsNullable = true)]
    public string HeaderOverride { get; init; } = string.Empty;

    /// <summary>
    ///     备注
    /// </summary>
    [SugarColumn(ColumnName = "remark", Length = 255, IsNullable = true)]
    public string Remark { get; init; } = string.Empty;

    /// <summary>
    ///     多 Key 模式的状态快照，JSON 文本，记录每个 Key 的启用状态、禁用原因与轮询位置
    /// </summary>
    [SugarColumn(ColumnName = "channel_info", ColumnDataType = "json", IsJson = true, IsNullable = true)]
    public JsonObject ChannelInfo { get; init; } = new();

    /// <summary>
    ///     其他设置，JSON 文本，存放 Azure 版本这类不需要检索的信息
    /// </summary>
    [SugarColumn(ColumnName = "settings", IsNullable = true)]
    public string OtherSettings { get; init; } = string.Empty;
}