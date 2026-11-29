namespace BrainrotApi.Core.Constant;

/// <summary>
///     令牌状态，数值与 new-api 的 <c>common.TokenStatus*</c> 一致
/// </summary>
/// <remarks>
///     对应 new-api: common/constants.go 的 TokenStatusEnabled / Disabled / Expired / Exhausted。
///     这几个值刻意不用 0，因为 0 是未赋值的默认值。
/// </remarks>
public enum TokenStatus
{
    /// <summary>
    ///     启用，只有这个状态能通过鉴权
    /// </summary>
    Enabled = 1,

    /// <summary>
    ///     已禁用
    /// </summary>
    Disabled = 2,

    /// <summary>
    ///     已过期
    /// </summary>
    Expired = 3,

    /// <summary>
    ///     额度已耗尽
    /// </summary>
    Exhausted = 4
}
