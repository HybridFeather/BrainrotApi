namespace BrainrotApi.Core.Constant;

/// <summary>
///     角色等级，数值与 new-api 的 <c>common.Role*</c> 一致
/// </summary>
/// <remarks>
///     对应 new-api: common/constants.go 的 RoleGuestUser / RoleCommonUser / RoleAdminUser / RoleRootUser。
///     这是等级比较用的旧模型；5-1 改造后权威绑定是 <c>users.role_id</c>，等级由角色表推导。
/// </remarks>
public static class Roles
{
    /// <summary>
    ///     未登录/访客
    /// </summary>
    public const int Guest = 0;

    /// <summary>
    ///     普通用户
    /// </summary>
    public const int Common = 1;

    /// <summary>
    ///     管理员
    /// </summary>
    public const int Admin = 10;

    /// <summary>
    ///     超级管理员
    /// </summary>
    public const int Root = 100;

    /// <summary>
    ///     判断等级值是否合法
    /// </summary>
    /// <param name="role">角色等级</param>
    /// <returns>四个已知等级之一返回 true</returns>
    public static bool IsValid(int role) => role is Guest or Common or Admin or Root;
}

/// <summary>
///     用户状态，数值与 new-api 的 <c>common.UserStatus*</c> 一致
/// </summary>
public enum UserStatus
{
    /// <summary>
    ///     已启用
    /// </summary>
    Enabled = 1,

    /// <summary>
    ///     已禁用
    /// </summary>
    Disabled = 2
}

/// <summary>
///     登录会话状态，字符串与 new-api 的 <c>model.UserSessionStatus*</c> 一致
/// </summary>
public static class UserSessionStatus
{
    /// <summary>
    ///     有效
    /// </summary>
    public const string Active = "active";

    /// <summary>
    ///     已吊销
    /// </summary>
    public const string Revoked = "revoked";
}
