using BrainrotApi.Core.Data.Entity.Infra;
using SqlSugar;

namespace BrainrotApi.Core.Data.Repository.Infra;

/// <summary>
///     系统实例的注册与心跳
/// </summary>
/// <remarks>
///     对应 new-api: model/system_instance.go。
/// </remarks>
public class SystemInstanceRepository(SqlSugarClient db) : RepositoryBase<SystemInstanceEntity>(db);
