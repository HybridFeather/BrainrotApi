using BrainrotApi.Core.Data.Entity.Infra;
using SqlSugar;

namespace BrainrotApi.Core.Data.Repository.Infra;

/// <summary>
///     旧版授权角色查询
/// </summary>
/// <remarks>
///     对应 new-api: model/authz_role.go。该表属于已下线的授权存储，Go 侧只有种子写入，
///     没有表内专用查询，因此这里保持通用读写。
/// </remarks>
public class AuthzRoleRepository(SqlSugarClient db) : RepositoryBase<AuthzRoleEntity>(db);
