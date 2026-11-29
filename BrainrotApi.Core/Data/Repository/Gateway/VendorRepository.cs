using BrainrotApi.Core.Data.Entity.Gateway;
using SqlSugar;

namespace BrainrotApi.Core.Data.Repository.Gateway;

/// <summary>
///     供应商查询
/// </summary>
/// <remarks>
///     对应 new-api: model/vendor_meta.go。
/// </remarks>
public class VendorRepository(SqlSugarClient db) : RepositoryBase<VendorEntity>(db);
