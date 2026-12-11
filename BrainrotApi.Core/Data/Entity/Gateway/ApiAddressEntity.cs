using SqlSugar;

namespace BrainrotApi.Core.Data.Entity.Gateway;

/// <summary>
/// 网关对外地址表：一行一条线路，供密钥页展示调用地址
/// </summary>
/// <remarks>
/// 数据量极小，但运营可能要增删线路或换域名，所以入库而不写进配置文件。
/// </remarks>
[SugarTable("gateway_api_address")]
public record ApiAddressEntity : BaseEntity
{
    /// <summary>
    /// 对外地址，直接展示给用户，不再额外拼接路径
    /// </summary>
    [SugarColumn(ColumnName = "address", Length = 255, IsNullable = false)]
    public string Address { get; init; } = string.Empty;

    /// <summary>
    /// 线路说明，例如「美东线路」「日本线路」
    /// </summary>
    [SugarColumn(ColumnName = "description", Length = 64, IsNullable = false)]
    public string Description { get; init; } = string.Empty;
}
