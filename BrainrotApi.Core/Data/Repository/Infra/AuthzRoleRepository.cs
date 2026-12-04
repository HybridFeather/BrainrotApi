using BrainrotApi.Core.Data.Entity.Infra;
using SqlSugar;

namespace BrainrotApi.Core.Data.Repository.Infra;

/// <summary>
/// 旧版授权角色查询
/// </summary>
public class AuthzRoleRepository(SqlSugarClient db) : RepositoryBase<AuthzRoleEntity>(db);
