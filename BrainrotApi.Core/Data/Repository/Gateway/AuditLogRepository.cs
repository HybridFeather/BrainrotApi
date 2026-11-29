using BrainrotApi.Core.Data.Entity.Gateway;
using SqlSugar;

namespace BrainrotApi.Core.Data.Repository.Gateway;

/// <summary>
///     审计日志的写入与按条件检索
/// </summary>
/// <remarks>
///     对应 new-api: model/audit_log.go。
/// </remarks>
public class AuditLogRepository(SqlSugarClient db) : RepositoryBase<AuditLogEntity>(db);
