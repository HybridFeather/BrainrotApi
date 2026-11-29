namespace BrainrotApi.Core.Security;

/// <summary>
///     认证失败，携带应返回给客户端的原因
/// </summary>
public class AuthException(string message) : Exception(message);