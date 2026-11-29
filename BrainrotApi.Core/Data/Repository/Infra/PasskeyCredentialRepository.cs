using BrainrotApi.Core.Data.Entity.Infra;
using SqlSugar;

namespace BrainrotApi.Core.Data.Repository.Infra;

/// <summary>
///     Passkey 凭据的读写
/// </summary>
/// <remarks>
///     对应 new-api: model/passkey.go。
///     读取时排除 <c>deleted_at</c> 非空的行，与 GORM 的软删默认行为保持一致。
/// </remarks>
public class PasskeyCredentialRepository(SqlSugarClient db) : RepositoryBase<PasskeyCredentialEntity>(db)
{
    /// <summary>
    ///     按用户查询其 Passkey 凭据
    /// </summary>
    /// <param name="userId">用户 id</param>
    /// <returns>用户未绑定凭据时返回 null</returns>
    public async Task<PasskeyCredentialEntity?> GetByUserIdAsync(int userId)
    {
        return await Db.Queryable<PasskeyCredentialEntity>()
            .Where(credential => credential.UserId == userId && credential.DeletedAt == null)
            .FirstAsync();
    }

    /// <summary>
    ///     按凭据 ID 查询，登录断言用它定位记录
    /// </summary>
    /// <param name="credentialId">凭据 ID 的 base64 文本</param>
    /// <returns>凭据不存在时返回 null</returns>
    public async Task<PasskeyCredentialEntity?> GetByCredentialIdAsync(string credentialId)
    {
        return await Db.Queryable<PasskeyCredentialEntity>()
            .Where(credential => credential.CredentialId == credentialId && credential.DeletedAt == null)
            .FirstAsync();
    }
}
