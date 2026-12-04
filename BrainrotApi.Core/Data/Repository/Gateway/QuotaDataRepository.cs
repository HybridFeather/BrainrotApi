using BrainrotApi.Core.Data.Entity.Gateway;
using SqlSugar;

namespace BrainrotApi.Core.Data.Repository.Gateway;

/// <summary>
/// 用量统计数据读写
/// </summary>
public class QuotaDataRepository(SqlSugarClient db) : RepositoryBase<QuotaDataEntity>(db);
