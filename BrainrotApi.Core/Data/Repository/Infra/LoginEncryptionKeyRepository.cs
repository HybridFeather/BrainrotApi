using BrainrotApi.Core.Data.Entity.Infra;
using SqlSugar;

namespace BrainrotApi.Core.Data.Repository.Infra;

/// <summary>
///     登录加密密钥的读取
/// </summary>
/// <remarks>
///     对应 new-api: model/password_crypto.go。
///     密钥只在启动时按槽位读一次，写入走"插入冲突则忽略"的语义，不走通用更新。
/// </remarks>
public class LoginEncryptionKeyRepository(SqlSugarClient db) : RepositoryBase<LoginEncryptionKeyEntity>(db)
{
    /// <summary>
    ///     按槽位查询密钥
    /// </summary>
    /// <param name="slot">密钥槽位名，目前只有 active</param>
    /// <returns>尚未生成密钥时返回 null</returns>
    public async Task<LoginEncryptionKeyEntity?> GetBySlotAsync(string slot)
    {
        return await Db.Queryable<LoginEncryptionKeyEntity>()
            .Where(key => key.Slot == slot)
            .FirstAsync();
    }
}
