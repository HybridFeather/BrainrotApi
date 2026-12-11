using System.Security.Cryptography;
using System.Text;
using BrainrotApi.Console.Context;
using BrainrotApi.Console.Object.DataTransfer.Key;
using BrainrotApi.Console.Object.View.Key;
using BrainrotApi.Console.Repository.Gateway;
using BrainrotApi.Core.Constant;
using BrainrotApi.Core.Data.Entity.Gateway;
using BrainrotApi.Core.Security;

namespace BrainrotApi.Console.Service;

/// <summary>
/// Key相关
/// </summary>
/// <param name="logger"></param>
/// <param name="tokenRepository"></param>
/// <param name="apiAddressRepository"></param>
/// <param name="userContext"></param>
public class KeyService(
    ILogger<KeyService> logger,
    TokenRepository tokenRepository,
    ApiAddressRepository apiAddressRepository,
    UserContext userContext)
{
    /// <summary>
    /// 密钥明文前缀，客户端提交时带它，鉴权时先剥掉
    /// </summary>
    private const string KeyPrefix = "sk-";

    /// <summary>
    /// 永不过期的过期时间标记，与 new-api 存量数据保持一致
    /// </summary>
    private const long PermanentExpiredTime = -1;

    /// <summary>
    /// 分页查询密钥
    /// </summary>
    /// <param name="request">筛选条件与分页</param>
    /// <returns>当前页数据与总数</returns>
    public async Task<SearchResponse> ListAsync(SearchRequest request)
    {
        var result = await tokenRepository.FindByConditionsAsync(request);
        return new SearchResponse
        {
            List = [.. result.list.Select(ToListView)],
            Count = result.totalRecords
        };
    }

    /// <summary>
    /// 查询单条密钥
    /// </summary>
    /// <param name="request">密钥主键</param>
    /// <returns>密钥详情</returns>
    public async Task<InfoResponse> InfoAsync(InfoRequest request)
    {
        var token = await tokenRepository.GetActiveByIdAsync(request.Id)
                    ?? throw new AuthException("密钥不存在");

        return ToInfoResponse(token);
    }

    /// <summary>
    /// 新建一条密钥，明文只在这次响应里返回
    /// </summary>
    /// <param name="request">创建参数</param>
    /// <returns>密钥明文</returns>
    public async Task<AddResponse> AddAsync(AddRequest request)
    {
        // 当前用户由认证过滤器写进上下文，这里直接取
        var userId = userContext.Id;
        if (userId <= 0) throw new AuthException("未登录");
        if (string.IsNullOrWhiteSpace(request.Name)) throw new AuthException("密钥名称不能为空");
        if (request.RemainQuota < 0) throw new AuthException("额度上限不能为负数");

        // 库里只存指纹和末四位，明文生成后仅在本次响应里出现一次
        var secret = Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLowerInvariant();
        var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        var token = new TokenEntity
        {
            UserId = userId,
            Name = request.Name.Trim(),
            KeyHash = HashKey(secret),
            KeyHint = secret[^4..],
            Status = TokenStatusEnum.Enabled,
            CreatedTime = now,
            AccessedTime = 0,
            ExpiredTime = request.ExpiredTime,
            RemainQuota = request.UnlimitedQuota ? 0 : request.RemainQuota,
            UnlimitedQuota = request.UnlimitedQuota,
            Group = request.Group,
            ModelLimits = string.Join(',', request.ModelLimits),
            ModelLimitsEnabled = request.ModelLimits.Count > 0,
            AllowIps = string.Join('\n', request.AllowIps),
            AllowUserQuotaQuery = true
        };

        if (!await tokenRepository.InsertAsync(token)) throw new AuthException("密钥写入失败");

        logger.LogInformation("用户 {UserId} 新建密钥 {Name}", userId, token.Name);

        return new AddResponse { Key = KeyPrefix + secret };
    }

    /// <summary>
    /// 修改密钥的配置项；额度与明文不在可改范围内
    /// </summary>
    /// <param name="request">修改参数，含主键</param>
    public async Task ModifyAsync(ModifyRequest request)
    {
        var token = await tokenRepository.GetActiveByIdAsync(request.Id)
                    ?? throw new AuthException("密钥不存在");
        if (string.IsNullOrWhiteSpace(request.Name)) throw new AuthException("密钥名称不能为空");

        var updated = token with
        {
            Name = request.Name.Trim(),
            ExpiredTime = NormalizeExpiredTime(request.ExpiredTime),
            Group = string.IsNullOrEmpty(request.Group) ? token.Group : request.Group,
            ModelLimits = string.Join(',', request.ModelLimits),
            ModelLimitsEnabled = request.ModelLimits.Count > 0,
            AllowIps = string.Join('\n', request.AllowIps)
        };

        if (await tokenRepository.UpdateAsync(updated) <= 0) throw new AuthException("密钥更新失败");
    }

    /// <summary>
    /// 把密钥改成请求里指定的状态
    /// </summary>
    /// <param name="request">密钥主键与目标状态</param>
    public async Task StatusAsync(StatusRequest request)
    {
        if (await tokenRepository.UpdateStatusAsync(request.Id, request.Status) <= 0)
            throw new AuthException("密钥不存在");
    }

    /// <summary>
    /// 删除一条密钥；令牌表有软删列，仓储的删除已覆写成写删除时间
    /// </summary>
    /// <param name="request">密钥主键</param>
    public async Task DeleteAsync(DeleteRequest request)
    {
        if (await tokenRepository.DeleteByIdAsync(request.Id) <= 0)
            throw new AuthException("密钥不存在");
    }

    /// <summary>
    /// 查询调用网关所需的地址
    /// </summary>
    /// <returns>各条线路的对外地址，没有配置时为空列表</returns>
    public async Task<UrlsResponse> UrlsAsync()
    {
        var rows = await apiAddressRepository.GetListAsync();

        return new UrlsResponse
        {
            List =
            [
                .. rows.Select(address => new ApiAddressItem
                {
                    Address = address.Address,
                    Description = address.Description
                })
            ]
        };
    }

    /// <summary>
    /// 计算密钥明文的 SHA-256 指纹，与网关鉴权使用同一算法
    /// </summary>
    /// <param name="secret">去掉 sk- 前缀的明文</param>
    private static string HashKey(string secret) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(secret))).ToLowerInvariant();

    /// <summary>
    /// 把实体映射成列表视图：只带表格要展示的字段
    /// </summary>    /// <param name="token">密钥实体</param>
    private static ApiKey ToListView(TokenEntity token) => new()
    {
        Id = token.Id,
        Name = token.Name,
        Hint = token.KeyHint,
        Status = token.Status,
        Group = token.Group,
        AccessedTime = token.AccessedTime,
        ExpiredTime = token.ExpiredTime,
        RemainQuota = token.RemainQuota,
        UsedQuota = token.UsedQuota,
        UnlimitedQuota = token.UnlimitedQuota
    };

    /// <summary>
    /// 把实体映射成详情响应：只带编辑弹窗回填需要的字段
    /// </summary>
    /// <param name="token">密钥实体</param>
    private static InfoResponse ToInfoResponse(TokenEntity token) => new()
    {
        Id = token.Id,
        Name = token.Name,
        Group = token.Group,
        ExpiredTime = token.ExpiredTime,
        ModelLimits = SplitModelLimits(token.ModelLimits),
        AllowIps = SplitAllowIps(token.AllowIps)
    };

    /// <summary>
    /// 过期时间归一：非正数一律记作永不过期，避免 0 与 -1 两种写法并存
    /// </summary>
    /// <param name="expiredTime">请求里的过期时刻</param>
    private static long NormalizeExpiredTime(long expiredTime) =>
        expiredTime > 0 ? expiredTime : PermanentExpiredTime;

    /// <summary>
    /// 拆分模型限制，库里以逗号拼接
    /// </summary>
    /// <param name="value">逗号分隔的模型名</param>
    private static List<string> SplitModelLimits(string value) =>
        string.IsNullOrEmpty(value)
            ? []
            : [.. value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)];

    /// <summary>
    /// 拆分 IP 白名单，库里以换行拼接
    /// </summary>
    /// <param name="value">换行分隔的地址</param>
    private static List<string> SplitAllowIps(string value) =>
        string.IsNullOrEmpty(value)
            ? []
            : [.. value.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)];
}
