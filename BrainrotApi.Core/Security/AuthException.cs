namespace BrainrotApi.Core.Security;

/// <summary>
///     认证失败，携带应返回给客户端的原因
/// </summary>
/// <param name="message">失败原因，可直接作为响应文案</param>
public class AuthException(string message) : Exception(message);
