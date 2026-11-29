using SqlSugar;

namespace BrainrotApi.Core.Data.Entity.Infra;

/// <summary>
///     登录加密密钥表，保存浏览器登录协议要用的服务端密钥材料
/// </summary>
/// <remarks>
///     对应 new-api: model/password_crypto.go 的 <c>LoginEncryptionKey</c>。
///     刻意与管理员可见的配置项分开存放，多个副本通过槽位唯一索引收敛到同一把密钥。
/// </remarks>
[SugarTable("infra_login_encryption_keys")]
public record LoginEncryptionKeyEntity
{
    /// <summary>
    ///     主键
    /// </summary>
    [SugarColumn(ColumnName = "id", IsPrimaryKey = true, IsIdentity = true)]
    public int Id { get; init; }

    /// <summary>
    ///     密钥槽位名，目前只有 active，唯一索引保证所有副本读到同一份密钥
    /// </summary>
    [SugarColumn(ColumnName = "slot", Length = 32, IsNullable = false)]
    public string Slot { get; init; } = string.Empty;

    /// <summary>
    ///     登录协议用的私钥 PEM 原文，启动时加载，禁止下发给客户端
    /// </summary>
    [SugarColumn(ColumnName = "private_key_pem", ColumnDataType = "text", IsNullable = false)]
    public string PrivateKeyPem { get; init; } = string.Empty;
}