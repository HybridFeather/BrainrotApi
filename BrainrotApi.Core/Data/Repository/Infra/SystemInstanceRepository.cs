using BrainrotApi.Core.Data.Entity.Infra;
using SqlSugar;

namespace BrainrotApi.Core.Data.Repository.Infra;

/// <summary>
/// 系统实例的注册与心跳
/// </summary>
public class SystemInstanceRepository(SqlSugarClient db) : RepositoryBase<SystemInstanceEntity>(db);
