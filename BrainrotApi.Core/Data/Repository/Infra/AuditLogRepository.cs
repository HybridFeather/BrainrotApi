using BrainrotApi.Core.Data.Entity.Gateway;
using BrainrotApi.Core.Data.Entity.Infra;
using SqlSugar;

namespace BrainrotApi.Core.Data.Repository.Infra;

/// <summary>
/// 审计日志的写入与按条件检索
/// </summary>
public class AuditLogRepository(SqlSugarClient db) : RepositoryBase<AuditLogEntity>(db);
