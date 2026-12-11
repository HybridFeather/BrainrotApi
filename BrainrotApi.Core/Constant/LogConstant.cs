namespace BrainrotApi.Core.Constant;

/// <summary>
/// 日志类型，数值与 new-api 的 <c>model.LogType*</c> 一致
/// </summary>
public enum LogTypeEnum
{
    /// <summary>
    /// 未知类型，承接脏数据或未写入类型的行，业务上不参与统计
    /// </summary>
    Unknown = 0,

    /// <summary>
    /// 充值
    /// </summary>
    TopUp = 1,

    /// <summary>
    /// 消费，真正调用网关产生的用量日志
    /// </summary>
    Consume = 2,

    /// <summary>
    /// 管理操作
    /// </summary>
    Manage = 3,

    /// <summary>
    /// 系统事件
    /// </summary>
    System = 4,

    /// <summary>
    /// 报错，调用失败但没有产生用量
    /// </summary>
    Error = 5,

    /// <summary>
    /// 退款
    /// </summary>
    Refund = 6,

    /// <summary>
    /// 登录
    /// </summary>
    Login = 7
}
