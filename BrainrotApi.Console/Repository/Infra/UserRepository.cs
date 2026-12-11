using BrainrotApi.Core.Data.Entity.Infra;
using SqlSugar;

namespace BrainrotApi.Console.Repository.Infra;

/// <summary>
/// 用户查询
/// </summary>
public class UserRepository(SqlSugarClient db)
{
    /// <summary>
    /// 按主键查询未删除的用户
    /// </summary>
    /// <param name="id">用户 id</param>
    /// <returns>不存在时返回 null</returns>
    public async Task<UserEntity?> GetByIdAsync(int id)
    {
        return await db.Queryable<UserEntity>()
            .Where(user => user.Id == id && user.DeletedAt == null)
            .FirstAsync();
    }

    /// <summary>
    /// 按用户名查询未删除的用户
    /// </summary>
    /// <param name="username">用户名</param>
    /// <returns>不存在时返回 null</returns>
    public async Task<UserEntity?> GetByUsernameAsync(string username)
    {
        return await db.Queryable<UserEntity>()
            .Where(user => user.Username == username && user.DeletedAt == null)
            .FirstAsync();
    }

    /// <summary>
    /// 按邮箱查询未删除的用户
    /// </summary>
    /// <param name="email">邮箱</param>
    /// <returns>命中唯一一条时返回该用户，零条或多条都返回 null</returns>
    public async Task<UserEntity?> GetByEmailAsync(string email)
    {
        var matches = await db.Queryable<UserEntity>()
            .Where(user => user.Email == email && user.DeletedAt == null)
            .Take(2)
            .ToListAsync();

        // 邮箱必须唯一标识一个账号；命中多条视为歧义，按无效处理
        return matches.Count == 1 ? matches[0] : null;
    }

    /// <summary>
    /// 认证版本自增，用于让该用户已签发的凭证全部失效
    /// </summary>
    /// <param name="id">用户 id</param>
    /// <returns>影响行数为 1 时返回 true</returns>
    public async Task<bool> AdvanceAuthVersionAsync(int id)
    {
        return await db.Updateable<UserEntity>()
            .SetColumns(user => user.AuthVersion == user.AuthVersion + 1)
            .Where(user => user.Id == id)
            .ExecuteCommandHasChangeAsync();
    }

    /// <summary>
    /// 只改昵称
    /// </summary>
    /// <param name="id">用户 id</param>
    /// <param name="displayName">新昵称</param>
    /// <returns>受影响的行数</returns>
    public async Task<int> UpdateDisplayNameAsync(int id, string displayName)
    {
        return await db.Updateable<UserEntity>()
            .SetColumns(user => new UserEntity { DisplayName = displayName })
            .Where(user => user.Id == id && user.DeletedAt == null)
            .ExecuteCommandAsync();
    }

    /// <summary>
    /// 只改密码哈希
    /// </summary>
    /// <param name="id">用户 id</param>
    /// <param name="password">bcrypt 哈希，不是明文</param>
    /// <returns>受影响的行数</returns>
    public async Task<int> UpdatePasswordAsync(int id, string password)
    {
        return await db.Updateable<UserEntity>()
            .SetColumns(user => new UserEntity { Password = password })
            .Where(user => user.Id == id && user.DeletedAt == null)
            .ExecuteCommandAsync();
    }
}