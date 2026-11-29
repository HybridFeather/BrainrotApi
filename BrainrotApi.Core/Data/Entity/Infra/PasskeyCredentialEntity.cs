using SqlSugar;

namespace BrainrotApi.Core.Data.Entity.Infra;

/// <summary>
///     Passkey 凭据表，保存 WebAuthn 注册产生的公钥凭据，一个用户一条
/// </summary>
/// <remarks>
///     对应 new-api: model/passkey.go 的 <c>PasskeyCredential</c>。
///     凭据 ID、公钥与 AAGUID 都以 base64 文本存放；登录断言只更新签名计数器与标志位，
///     注册身份字段在断言路径上不可变。
/// </remarks>
[SugarTable("infra_passkey_credentials")]
public class PasskeyCredentialEntity
{
    /// <summary>
    ///     主键
    /// </summary>
    [SugarColumn(ColumnName = "id", IsPrimaryKey = true, IsIdentity = true)]
    public int Id { get; init; }

    /// <summary>
    ///     凭据所属用户，唯一索引保证一个用户只绑定一条凭据
    /// </summary>
    [SugarColumn(ColumnName = "user_id", IsNullable = false)]
    public int UserId { get; init; }

    /// <summary>
    ///     注册时使用的依赖方标识，绑定后不允许换成别的域
    /// </summary>
    [SugarColumn(ColumnName = "rp_id", Length = 253, IsNullable = true)]
    public string RpId { get; init; } = string.Empty;

    /// <summary>
    ///     凭据 ID 的 base64 文本，全局唯一，登录断言靠它定位记录
    /// </summary>
    [SugarColumn(ColumnName = "credential_id", Length = 512, IsNullable = false)]
    public string CredentialId { get; init; } = string.Empty;

    /// <summary>
    ///     凭据公钥的 base64 文本，验证断言签名时使用
    /// </summary>
    [SugarColumn(ColumnName = "public_key", ColumnDataType = "text", IsNullable = false)]
    public string PublicKey { get; init; } = string.Empty;

    /// <summary>
    ///     注册时的认证器证明类型
    /// </summary>
    [SugarColumn(ColumnName = "attestation_type", Length = 255, IsNullable = true)]
    public string AttestationType { get; init; } = string.Empty;

    /// <summary>
    ///     认证器型号标识的 base64 文本
    /// </summary>
    [SugarColumn(ColumnName = "aaguid", Length = 512, IsNullable = true)]
    public string Aaguid { get; init; } = string.Empty;

    /// <summary>
    ///     最近一次断言返回的签名计数器，用来发现凭据被复制到别的认证器
    /// </summary>
    [SugarColumn(ColumnName = "sign_count", IsNullable = true)]
    public int SignCount { get; init; }

    /// <summary>
    ///     是否已触发克隆告警，即计数器出现回退
    /// </summary>
    [SugarColumn(ColumnName = "clone_warning", IsNullable = true)]
    public bool CloneWarning { get; init; }

    /// <summary>
    ///     断言时认证器是否确认用户在场
    /// </summary>
    [SugarColumn(ColumnName = "user_present", IsNullable = true)]
    public bool UserPresent { get; init; }

    /// <summary>
    ///     断言时认证器是否确认用户已通过本地验证（指纹、PIN 等）
    /// </summary>
    [SugarColumn(ColumnName = "user_verified", IsNullable = true)]
    public bool UserVerified { get; init; }

    /// <summary>
    ///     凭据是否允许被认证器备份
    /// </summary>
    [SugarColumn(ColumnName = "backup_eligible", IsNullable = true)]
    public bool BackupEligible { get; init; }

    /// <summary>
    ///     凭据当前是否处于已备份状态
    /// </summary>
    [SugarColumn(ColumnName = "backup_state", IsNullable = true)]
    public bool BackupState { get; init; }

    /// <summary>
    ///     认证器支持的传输方式列表 JSON 文本，注册时写入，断言路径不修改
    /// </summary>
    [SugarColumn(ColumnName = "transports", ColumnDataType = "text", IsNullable = true)]
    public string Transports { get; init; } = string.Empty;

    /// <summary>
    ///     认证器附着形态，platform 或 cross-platform
    /// </summary>
    [SugarColumn(ColumnName = "attachment", Length = 32, IsNullable = true)]
    public string Attachment { get; init; } = string.Empty;

    /// <summary>
    ///     最后一次成功断言的时间
    /// </summary>
    [SugarColumn(ColumnName = "last_used_at", IsNullable = true)]
    public DateTime? LastUsedAt { get; init; }

    /// <summary>
    ///     创建时间
    /// </summary>
    [SugarColumn(ColumnName = "created_at", IsNullable = true)]
    public DateTime CreatedAt { get; init; }

    /// <summary>
    ///     更新时间
    /// </summary>
    [SugarColumn(ColumnName = "updated_at", IsNullable = true)]
    public DateTime UpdatedAt { get; init; }

    /// <summary>
    ///     软删时间，非空表示凭据已解绑
    /// </summary>
    [SugarColumn(ColumnName = "deleted_at", IsNullable = true)]
    public DateTime? DeletedAt { get; init; }
}