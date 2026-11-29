using BrainrotApi.Core.Data.Entity.Infra;
using SqlSugar;

namespace BrainrotApi.Core.Data.Repository.Infra;

/// <summary>
///     自定义 OAuth 提供方配置的读取
/// </summary>
/// <remarks>
///     对应 new-api: model/custom_oauth_provider.go。
///     登录页只取启用的提供方，其余场景按固定顺序列出全部；写入要同时推进同步主题，属于服务层事务。
/// </remarks>
public class CustomOAuthProviderRepository(SqlSugarClient db) : RepositoryBase<CustomOAuthProviderEntity>(db)
{
    /// <summary>
    ///     按 URL 标识查询提供方，登录回调凭它认出是哪个提供方
    /// </summary>
    /// <param name="slug">提供方的 URL 标识</param>
    /// <returns>不存在时返回 null</returns>
    public async Task<CustomOAuthProviderEntity?> GetBySlugAsync(string slug)
    {
        return await Db.Queryable<CustomOAuthProviderEntity>()
            .Where(provider => provider.Slug == slug)
            .FirstAsync();
    }

    /// <summary>
    ///     列出全部启用的提供方，按主键升序
    /// </summary>
    /// <returns>提供方列表，无命中时为空集合</returns>
    public async Task<List<CustomOAuthProviderEntity>> ListEnabledAsync()
    {
        return await Db.Queryable<CustomOAuthProviderEntity>()
            .Where(provider => provider.Enabled)
            .OrderBy(provider => provider.Id, OrderByType.Asc)
            .ToListAsync();
    }
}
