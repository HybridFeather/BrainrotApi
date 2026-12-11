using BrainrotApi.Core.Data.Entity.Gateway;
using BrainrotApi.Core.Data.Entity.Infra;
using Microsoft.Extensions.Logging;
using SqlSugar;

namespace BrainrotApi.Core.Data;

/// <summary>
/// 数据库初始化程序
/// </summary>
/// <param name="db">SqlSugar 客户端</param>
/// <param name="logger">日志</param>
public class DatabaseInitializer(SqlSugarClient db, ILogger<DatabaseInitializer> logger)
{
    /// <summary>
    /// 初始化
    /// </summary>
    public async Task InitializeAsync()
    {
        try
        {
            logger.LogInformation("Starting database initialization");

            // 建库
            db.DbMaintenance.CreateDatabase();

            // 一些初始化设置
            var dbResult = await db.UseTranAsync(async () =>
            {
                // 这些是业务相关
                //db.CodeFirst.InitTables<AbilityEntity>();
                db.CodeFirst.InitTables<ApiAddressEntity>();
                db.CodeFirst.InitTables<ChannelEntity>();
                db.CodeFirst.InitTables<ChannelGroupEntity>();
                db.CodeFirst.InitTables<ChannelKeyEntity>();
                db.CodeFirst.InitTables<ChannelModelEntity>();
                db.CodeFirst.InitTables<CheckingEntity>();
                db.CodeFirst.InitTables<LedgerDailyEntity>();
                db.CodeFirst.InitTables<LedgerEntity>();
                db.CodeFirst.InitTables<LogEntity>();
                db.CodeFirst.InitTables<MidjourneyEntity>();
                db.CodeFirst.InitTables<ModelEntity>();
                db.CodeFirst.InitTables<PaymentEventEntity>();
                db.CodeFirst.InitTables<PrefillGroupEntity>();
                db.CodeFirst.InitTables<QuotaDataEntity>();
                db.CodeFirst.InitTables<RedemptionEntity>();
                db.CodeFirst.InitTables<SubscriptionOrderEntity>();
                db.CodeFirst.InitTables<SubscriptionPlanEntity>();
                db.CodeFirst.InitTables<SubscriptionPreConsumeRecordEntity>();
                db.CodeFirst.InitTables<TaskEntity>();
                db.CodeFirst.InitTables<TaskPluginEntity>();
                db.CodeFirst.InitTables<TokenEntity>();
                db.CodeFirst.InitTables<TopUpEntity>();
                db.CodeFirst.InitTables<UserGroupChannelEntity>();
                db.CodeFirst.InitTables<UserSubscriptionEntity>();
                db.CodeFirst.InitTables<VendorEntity>();

                // 这些是后台系统相关
                db.CodeFirst.InitTables<AuditLogEntity>();
                db.CodeFirst.InitTables<AuthFlowEntity>();
                db.CodeFirst.InitTables<AuthzRoleEntity>();
                db.CodeFirst.InitTables<CasbinRuleEntity>();
                db.CodeFirst.InitTables<CustomOAuthProviderEntity>();
                db.CodeFirst.InitTables<ExternalIdentityClaimEntity>();
                db.CodeFirst.InitTables<LoginEncryptionKeyEntity>();
                db.CodeFirst.InitTables<MenuEntity>();
                db.CodeFirst.InitTables<OptionEntity>();
                db.CodeFirst.InitTables<PasskeyCredentialEntity>();
                db.CodeFirst.InitTables<PerfMetricEntity>();
                db.CodeFirst.InitTables<RoleEntity>();
                db.CodeFirst.InitTables<RoleMenuEntity>();
                db.CodeFirst.InitTables<SetupEntity>();
                db.CodeFirst.InitTables<SystemInstanceEntity>();
                db.CodeFirst.InitTables<SystemTaskEntity>();
                db.CodeFirst.InitTables<SystemTaskLockEntity>();
                db.CodeFirst.InitTables<TwoFactorBackupCodeEntity>();
                db.CodeFirst.InitTables<TwoFactorEntity>();
                db.CodeFirst.InitTables<UserAccessTokenEntity>();
                db.CodeFirst.InitTables<UserEntity>();
                db.CodeFirst.InitTables<UserGroupEntity>();
                db.CodeFirst.InitTables<UserOAuthBindingEntity>();
                db.CodeFirst.InitTables<UserRoleEntity>();
                db.CodeFirst.InitTables<UserSessionEntity>();

                await Task.CompletedTask;
            });

            if (!dbResult.IsSuccess)
            {
                throw dbResult.ErrorException;
            }

            logger.LogInformation("Database initialization completed");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to initialize database tables");
            throw;
        }
    }
}