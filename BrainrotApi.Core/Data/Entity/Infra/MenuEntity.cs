using SqlSugar;

namespace BrainrotApi.Core.Data.Entity.Infra;

/// <summary>
///     菜单表，既是控制台导航树的节点，也是权限层实际校验的最小单位
/// </summary>
/// <remarks>
///     <para>
///         对应 new-api: model/menu.go 的 <c>Menu</c>，物理表名取 model/table_names.go 的
///         <c>TableInfraMenus</c>。
///     </para>
///     <para>
///         id 是初始化流程写入的稳定字符串标识，例如 ops.channel.query；name_key 是 i18n key，
///         从不存显示文本。type 区分目录（0）、页面（1）与接口节点（2），只有接口节点带 api 路径，
///         权限层正是按它判定能否访问。
///     </para>
/// </remarks>
[SugarTable("infra_menus")]
public class MenuEntity
{
    /// <summary>
    ///     主键，初始化流程写入的稳定字符串标识，例如 ops.channel.query
    /// </summary>
    [SugarColumn(ColumnName = "id", Length = 64, IsPrimaryKey = true)]
    public string Id { get; init; } = string.Empty;

    /// <summary>
    ///     菜单名的 i18n key，控制台按当前语言渲染成显示文本
    /// </summary>
    [SugarColumn(ColumnName = "name_key", Length = 128, IsNullable = false)]
    public string NameKey { get; init; } = string.Empty;

    /// <summary>
    ///     节点类型：0 目录、1 页面、2 接口
    /// </summary>
    [SugarColumn(ColumnName = "type", IsNullable = false)]
    public int Type { get; init; }

    /// <summary>
    ///     父节点 id，顶层节点为空字符串
    /// </summary>
    [SugarColumn(ColumnName = "parent_id", Length = 64, IsNullable = false)]
    public string ParentId { get; init; } = string.Empty;

    /// <summary>
    ///     前端路由路径，页面节点才有意义
    /// </summary>
    [SugarColumn(ColumnName = "router", Length = 255, IsNullable = false)]
    public string Router { get; init; } = string.Empty;

    /// <summary>
    ///     后端接口路径，接口节点才有意义，权限层按它判定能否访问
    /// </summary>
    [SugarColumn(ColumnName = "api", Length = 255, IsNullable = false)]
    public string Api { get; init; } = string.Empty;

    /// <summary>
    ///     该菜单可授权的访问令牌范围，例如 channel:read；为空表示不产生令牌范围
    /// </summary>
    [SugarColumn(ColumnName = "scope", Length = 64, IsNullable = false)]
    public string Scope { get; init; } = string.Empty;

    /// <summary>
    ///     图标名
    /// </summary>
    [SugarColumn(ColumnName = "icon", Length = 64, IsNullable = false)]
    public string Icon { get; init; } = string.Empty;

    /// <summary>
    ///     显示顺序，值小的排在前面
    /// </summary>
    [SugarColumn(ColumnName = "sort", IsNullable = false)]
    public int Sort { get; init; }

    /// <summary>
    ///     是否启用，停用的菜单不可被授予、也不参与导航
    /// </summary>
    [SugarColumn(ColumnName = "enabled", IsNullable = false)]
    public bool Enabled { get; init; }

    /// <summary>
    ///     创建时间，Unix 秒
    /// </summary>
    [SugarColumn(ColumnName = "created_at", IsNullable = false)]
    public long CreatedAt { get; init; }

    /// <summary>
    ///     最后更新时间，Unix 秒
    /// </summary>
    [SugarColumn(ColumnName = "updated_at", IsNullable = false)]
    public long UpdatedAt { get; init; }

    /// <summary>
    ///     软删时间，非空表示该菜单已删除
    /// </summary>
    [SugarColumn(ColumnName = "deleted_at", IsNullable = true)]
    public DateTime? DeletedAt { get; init; }
}
