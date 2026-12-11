using BrainrotApi.Core.Data.Entity.Infra;

namespace BrainrotApi.Console.Context;

/// <summary>
/// 管理面的当前用户上下文，按请求存活，由认证过滤器在鉴权阶段填充
/// </summary>
public class UserContext
{
    /// <summary>
    /// 当前用户 id，未登录为 0
    /// </summary>
    public int Id { get; private set; }

    /// <summary>
    /// 当前用户名，未登录为空串
    /// </summary>
    public string Username { get; private set; } = string.Empty;

    /// <summary>
    /// 权威角色绑定 id
    /// </summary>
    public int RoleId { get; private set; }

    /// <summary>
    /// 当前会话标识，未登录为空串
    /// </summary>
    public string SessionId { get; private set; } = string.Empty;

    /// <summary>
    /// 本请求使用的原始 Authorization 值
    /// </summary>
    public string Token { get; private set; } = string.Empty;

    /// <summary>
    /// 是否已经通过认证
    /// </summary>
    public bool IsAuthenticated => Id > 0;

    /// <summary>
    /// 认证通过后写入当前用户
    /// </summary>
    /// <param name="user">已校验的用户</param>
    /// <param name="sessionId">会话标识</param>
    /// <param name="token">原始 Authorization 值</param>
    public void Set(UserEntity user, string sessionId, string token)
    {
        Id = user.Id;
        Username = user.Username;
        RoleId = user.RoleId;
        SessionId = sessionId;
        Token = token;
    }
}
