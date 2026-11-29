using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using SqlSugar;

namespace BrainrotApi.Core.Data;

/// <summary>
///     SqlSugar 客户端构造入口，管理后台与中转服务共用
/// </summary>
public static class SqlSugarSetup
{
    /// <summary>
    ///     连接字符串在配置中的键名，环境变量覆盖名为 ConnectionStrings__DefaultConnection
    /// </summary>
    public const string ConnectionStringName = "DefaultConnection";

    /// <summary>
    ///     把连接串与固定参数写入 SqlSugar 的连接配置
    /// </summary>
    /// <param name="config">待填充的连接配置，作为 Options 实例使用</param>
    /// <param name="configuration">应用配置</param>
    public static void ApplyDefaults(ConnectionConfig config, IConfiguration configuration)
    {
        config.ConnectionString = configuration.GetConnectionString(ConnectionStringName)
                                  ?? throw new InvalidOperationException(
                                      $"未配置连接字符串 ConnectionStrings:{ConnectionStringName}。");
        config.DbType = DbType.PostgreSQL;
        config.IsAutoCloseConnection = true;
        config.InitKeyType = InitKeyType.Attribute;
    }

    /// <summary>
    ///     按连接配置创建 SqlSugar 客户端
    /// </summary>
    /// <param name="config">连接配置</param>
    /// <param name="logger">日志器，用于输出执行的 SQL 与数据库错误</param>
    /// <returns>未连接的客户端实例，由 DI 的 Scoped 生命周期管理</returns>
    public static SqlSugarClient GetClient(ConnectionConfig config, ILogger logger)
    {
        var client = new SqlSugarClient(config);

        client.Aop.OnLogExecuting = (sql, parameters) =>
            logger.LogDebug("SQL: {Sql}{NewLine}参数: {Parameters}",
                sql,
                Environment.NewLine,
                string.Join(", ", parameters.Select(parameter => $"{parameter.ParameterName}={parameter.Value}")));

        client.Aop.OnError = exception =>
            logger.LogError(exception, "SQL 执行失败: {Sql}", exception.Sql);

        return client;
    }
}
