using BrainrotApi.Core.Data.Entity.Gateway;
using SqlSugar;

namespace BrainrotApi.Core.Data.Repository.Gateway;

/// <summary>
/// 模型元数据查询
/// </summary>
public class ModelRepository(SqlSugarClient db) : RepositoryBase<ModelEntity>(db);
