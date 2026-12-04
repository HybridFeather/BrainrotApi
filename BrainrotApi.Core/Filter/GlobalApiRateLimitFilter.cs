using BrainrotApi.Core.Setting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace BrainrotApi.Core.Filter;

/// <summary>
/// 全局限流，按来源 IP 走滑动窗口
/// </summary>
public class GlobalApiRateLimitFilter(IOptions<RateLimitOptions> options, IMemoryCache cache)
    : IAsyncAuthorizationFilter
{
    /// <summary>
    /// 计数器在缓存里的键前缀
    /// </summary>
    private const string CacheKeyPrefix = "rate-limit:ga:";

    /// <summary>
    /// 请求进门时计数，超窗口上限就返回 429
    /// </summary>
    /// <param name="context">授权上下文</param>
    public Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        var settings = options.Value;
        if (!settings.GlobalApiEnabled) return Task.CompletedTask;

        var http = context.HttpContext;
        var key = CacheKeyPrefix + ClientIp(http);
        var counter = cache.GetOrCreate(key, entry =>
        {
            // 空闲 20 分钟自动淘汰，与 new-api 的限流键过期时间一致
            entry.SlidingExpiration = TimeSpan.FromMinutes(20);
            return new SlidingWindowCounter();
        })!;

        if (counter.TryAcquire(settings.GlobalApiNum, settings.GlobalApiDurationSeconds)) return Task.CompletedTask;

        // 滑动窗口算不出剩余时间，按整个窗口长度给客户端一个上限
        http.Response.Headers["Retry-After"] = settings.GlobalApiDurationSeconds.ToString();
        context.Result = new StatusCodeResult(StatusCodes.Status429TooManyRequests);
        return Task.CompletedTask;
    }

    /// <summary>
    /// 取来源 IP
    /// </summary>
    /// <param name="http">当前请求</param>
    private static string ClientIp(HttpContext http) =>
        http.Connection.RemoteIpAddress?.ToString() ?? "unknown";
}

/// <summary>
/// 滑动窗口计数器，按秒记录请求时间戳
/// </summary>
internal sealed class SlidingWindowCounter
{
    private readonly object _gate = new();
    private readonly Queue<long> _timestamps = new();

    /// <summary>
    /// 尝试占用一个名额
    /// </summary>
    /// <param name="maxRequests">窗口内允许的请求数</param>
    /// <param name="windowSeconds">窗口长度，秒</param>
    /// <returns>放行返回 true，超额返回 false</returns>
    public bool TryAcquire(int maxRequests, int windowSeconds)
    {
        var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        lock (_gate)
        {
            // 先丢掉滑出窗口的时间戳，剩下的才是当前窗口内的请求数
            while (_timestamps.Count > 0 && now - _timestamps.Peek() >= windowSeconds) _timestamps.Dequeue();

            if (_timestamps.Count >= maxRequests) return false;

            _timestamps.Enqueue(now);
            return true;
        }
    }
}
