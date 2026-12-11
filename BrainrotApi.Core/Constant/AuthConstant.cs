namespace BrainrotApi.Core.Constant;

/// <summary>
/// 用户状态，数值与 new-api 的 <c>common.UserStatus*</c> 一致
/// </summary>
public enum UserStatusEnum
{
    /// <summary>
    /// 未知状态，承接脏数据或未写入状态的行，一律按不可用处理
    /// </summary>
    Unknown = 0,

    /// <summary>
    /// 已启用
    /// </summary>
    Enabled = 1,

    /// <summary>
    /// 已禁用
    /// </summary>
    Disabled = 2
}

/// <summary>
/// 登录会话状态，字符串与 new-api 的 <c>model.UserSessionStatus*</c> 一致
/// </summary>
public static class UserSessionStatus
{
    /// <summary>
    /// 有效
    /// </summary>
    public const string Active = "active";

    /// <summary>
    /// 已吊销
    /// </summary>
    public const string Revoked = "revoked";
}
