namespace BrainrotApi.Core.Constant;

/// <summary>
/// 令牌状态，数值与 new-api 的 <c>common.TokenStatus*</c> 一致
/// </summary>
public enum TokenStatusEnum
{
    /// <summary>
    /// 未知状态，承接脏数据或未写入状态的行，一律按不可用处理
    /// </summary>
    Unknown = 0,

    /// <summary>
    /// 启用，只有这个状态能通过鉴权
    /// </summary>
    Enabled = 1,

    /// <summary>
    /// 已禁用
    /// </summary>
    Disabled = 2,

    /// <summary>
    /// 已过期
    /// </summary>
    Expired = 3,

    /// <summary>
    /// 额度已耗尽
    /// </summary>
    Exhausted = 4
}
