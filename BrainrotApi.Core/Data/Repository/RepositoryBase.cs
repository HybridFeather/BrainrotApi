using System.Linq.Expressions;
using SqlSugar;

namespace BrainrotApi.Core.Data.Repository;

/// <summary>
///     仓储基类，收拢单表通用读写
/// </summary>
/// <remarks>
///     对应 new-api: model 层各文件里的通用 GORM 调用。
///     只提供不改变语义的基础操作；带业务条件的查询写在各自的仓储里。
/// </remarks>
/// <typeparam name="TEntity">实体类型</typeparam>
public abstract class RepositoryBase<TEntity>(SqlSugarClient db) where TEntity : class, new()
{
    /// <summary>
    ///     数据库客户端，子类写表内专用查询时使用
    /// </summary>
    protected SqlSugarClient Db { get; } = db;

    /// <summary>
    ///     按主键查询
    /// </summary>
    /// <param name="id">主键值</param>
    /// <returns>不存在时返回 null</returns>
    public async Task<TEntity?> GetByIdAsync(object id)
    {
        return await Db.Queryable<TEntity>().InSingleAsync(id);
    }

    /// <summary>
    ///     按条件查询列表
    /// </summary>
    /// <param name="where">条件表达式</param>
    /// <returns>结果列表，无命中时为空集合</returns>
    public Task<List<TEntity>> ListAsync(Expression<Func<TEntity, bool>> where) =>
        Db.Queryable<TEntity>().Where(where).ToListAsync();

    /// <summary>
    ///     按条件查询第一条
    /// </summary>
    /// <param name="where">条件表达式</param>
    /// <returns>无命中时返回 null</returns>
    public async Task<TEntity?> FirstAsync(Expression<Func<TEntity, bool>> where)
    {
        return await Db.Queryable<TEntity>().Where(where).FirstAsync();
    }

    /// <summary>
    ///     按条件统计
    /// </summary>
    /// <param name="where">条件表达式</param>
    /// <returns>命中行数</returns>
    public Task<int> CountAsync(Expression<Func<TEntity, bool>> where) =>
        Db.Queryable<TEntity>().Where(where).CountAsync();

    /// <summary>
    ///     插入一条记录
    /// </summary>
    /// <param name="entity">实体</param>
    /// <returns>插入成功返回 true</returns>
    public async Task<bool> InsertAsync(TEntity entity) => await Db.Insertable(entity).ExecuteCommandAsync() > 0;

    /// <summary>
    ///     按主键更新整条记录
    /// </summary>
    /// <param name="entity">实体</param>
    /// <returns>受影响行数</returns>
    public Task<int> UpdateAsync(TEntity entity) => Db.Updateable(entity).ExecuteCommandAsync();

    /// <summary>
    ///     按主键删除
    /// </summary>
    /// <param name="id">主键值</param>
    /// <returns>受影响行数</returns>
    public Task<int> DeleteByIdAsync(object id) => Db.Deleteable<TEntity>().In(id).ExecuteCommandAsync();
}
