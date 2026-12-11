using BrainrotApi.Console.Context;
using BrainrotApi.Console.Object.DataTransfer.Account;
using BrainrotApi.Console.Repository.Infra;
using BrainrotApi.Console.Util;
using BrainrotApi.Core.Security;

namespace BrainrotApi.Console.Service;

/// <summary>
/// 账户设置：改昵称与改密码
/// </summary>
/// <param name="logger">日志</param>
/// <param name="userRepository">用户仓储</param>
/// <param name="userContext">当前请求的用户上下文</param>
public class AccountService(
    ILogger<AccountService> logger,
    UserRepository userRepository,
    UserContext userContext)
{
    /// <summary>
    /// 查询账户资料
    /// </summary>
    /// <returns>用户名、昵称与邮箱</returns>
    public async Task<AccountInfoResponse> InfoAsync()
    {
        var userId = RequireUserId();
        var user = await userRepository.GetByIdAsync(userId)
                   ?? throw new AuthException("用户不存在");

        return new AccountInfoResponse
        {
            Username = user.Username,
            DisplayName = user.DisplayName,
            Email = user.Email
        };
    }

    /// <summary>
    /// 重命名，只改昵称
    /// </summary>
    /// <param name="request">新昵称</param>
    public async Task RenameAsync(RenameRequest request)
    {
        var userId = RequireUserId();
        var displayName = request.DisplayName.Trim();
        if (displayName.Length == 0) throw new AuthException("昵称不能为空");

        if (await userRepository.UpdateDisplayNameAsync(userId, displayName) <= 0)
            throw new AuthException("昵称更新失败");

        logger.LogInformation("用户 {UserId} 将昵称改为 {DisplayName}", userId, displayName);
    }

    /// <summary>
    /// 修改密码：先校验旧密码，再写新哈希，最后吊销既有会话
    /// </summary>
    /// <param name="request">旧密码与新密码</param>
    public async Task ModifyPasswordAsync(ModifyPasswordRequest request)
    {
        var userId = RequireUserId();
        var user = await userRepository.GetByIdAsync(userId)
                   ?? throw new AuthException("用户不存在");

        if (!PasswordHasher.Verify(request.CurrentPassword, user.Password))
            throw new AuthException("旧密码不正确");

        if (request.NewPassword == request.CurrentPassword)
            throw new AuthException("新密码不能与旧密码相同");

        var hash = PasswordHasher.Hash(request.NewPassword);
        if (await userRepository.UpdatePasswordAsync(userId, hash) <= 0)
            throw new AuthException("密码更新失败");

        // 改密码之后旧凭据必须立刻失效，不能等到令牌自然过期
        await userRepository.AdvanceAuthVersionAsync(userId);

        logger.LogInformation("用户 {UserId} 修改密码，已吊销既有会话", userId);
    }

    /// <summary>
    /// 取当前登录用户，未登录直接失败
    /// </summary>
    /// <returns>用户 id</returns>
    private int RequireUserId()
    {
        var userId = userContext.Id;
        return userId > 0 ? userId : throw new AuthException("未登录");
    }
}
