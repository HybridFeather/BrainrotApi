# Service 迁移清单

本文档跟踪 `../new-api/service/` 到 `BrainrotApi.Infrastructure/Service/` 的迁移进度。

## 排序原则

**按依赖就绪度排，不按行数排。** new-api 的 service 包共 78 个文件、16,858 行，但行数少的未必简单：

| 例子 | 行数 | 为什么不简单 |
| --- | --- | --- |
| `convert.go` | 21 | 只是 `relayconvert` 的薄壳，转发面转换层没搬过来 |
| `usage_helpr.go` | 30 | 依赖 `relaykit/dto` 与 `tokenkit` |
| `return_path.go` | 9 | 依赖 `setting/system_setting.ServerAddress` |

所以顺序是：**无依赖 → 只依赖仓储 → 依赖配置 → 依赖转发面**。

## 难度标尺

| 标记 | 含义 |
| --- | --- |
| ★ | 纯函数或薄封装，无外部依赖 |
| ★★ | 只依赖已有的实体与仓储 |
| ★★★ | 需要先补配置/设置读取，或引入一个第三方算法 |
| ★★★★ | 需要转发面基础设施（relaykit DTO、RelayInfo） |
| ★★★★★ | 大件，跨多个子系统，最后做 |

## 已完成

| Service | Go 源 | C# 位置 | 备注 |
| --- | --- | --- | --- |
| 会话签发与校验 | `auth_session.go`（458 行） | `Service/Infra/AuthSessionService` | 刷新令牌轮换未实现 |
| 访问令牌 | `auth_token.go`（192 行） | `Service/Infra/JwtService` | 只做 dashboard 令牌，`security_proof` 未实现 |

## 第一批：无依赖，可立即开工

| # | Service | Go 源 | 行数 | 难度 | 状态 |
| --- | --- | --- | --- | --- | --- |

| 1 | 错误类型与错误码 | `error.go` | 215 | ★★ | 未开始 |
| 2 | 资源分组与倍率解析 | `group.go` | 124 | ★★ | 未开始 |
| 3 | 通知限流 | `notify-limit.go` | 85 | ★ | 未开始 |
| 4 | 响应转换分派（OpenAI↔Claude↔Gemini） | `convert.go` | 21 | ★★ | 未开始 |
| 5 | 请求转换分派 | `request_converter.go` | 64 | ★★ | 未开始 |
| 6 | 响应转换分派（另一组） | `response_converter.go` | 35 | ★★ | 未开始 |

> 5–7 是转发面的薄壳。骨架可以先建，等 relay DTO 到位再填实体。

## 第二批：只依赖已有实体与仓储

| # | Service | Go 源 | 行数 | 难度 | 状态 |
| --- | --- | --- | --- | --- | --- |
| 8 | 账号安全设置 | `account_security.go` | 52 | ★★ | 未开始 |
| 9 | 两步验证 | `twofa.go` | 61 | ★★★ | 未开始 |
| 7 | 认证数据清理 | `auth_cleanup.go` | 50 | ★★ | **已完成** |
| 11 | 邮箱绑定 | `email_binding.go` | 194 | ★★ | 未开始 |
| 12 | 登录验证状态 | `login_verification.go` | 177 | ★★★ | 未开始 |
| 13 | 个人访问令牌 scope | `access_token_scope.go` | 261 | ★★★ | 未开始 |
| 14 | 模型广场排序 | `model_square_order.go` | 109 | ★★ | 未开始 |
| 15 | 日志导出 | `log_export.go` | 57 | ★★ | 未开始 |
| 16 | 下载 | `download.go` | 59 | ★★★ | 未开始 |
| 17 | Webhook 投递 | `webhook.go` | 107 | ★★★ | 未开始 |

> 9 需要 TOTP（RFC 6238），.NET 无内置实现，要么自己写 HMAC-SHA1 截断，要么引入包。
> 12、13 需要等 `RbacAuthorizationFilter` 的菜单与 scope 模型定型。

## 第三批：需要先补配置与设置

| # | Service | Go 源 | 行数 | 难度 | 状态 |
| --- | --- | --- | --- | --- | --- |
| 18 | 支付回跳地址 | `return_path.go` | 9 | ★★ | 未开始 |
| 19 | 系统实例 | `system_instance.go` | 122 | ★★★ | 未开始 |
| 20 | 用户通知 | `user_notify.go` | 263 | ★★★ | 未开始 |
| 21 | 订阅重置任务 | `subscription_reset_task.go` | 83 | ★★★ | 未开始 |
| 22 | 系统任务 | `system_task.go` | 472 | ★★★★ | 未开始 |
| 23 | 节点同步 | `node_sync.go` | 386 | ★★★★ | 未开始 |
| 24 | 排行榜 | `rankings.go` | 537 | ★★★★ | 未开始 |
| 25 | 安全验证（step-up） | `security_verification.go` | 636 | ★★★★★ | 未开始 |

**前置缺口**：`../new-api/setting/`（5,581 行）没有迁移。18–25 都读全局配置，做之前需要先落地一个「设置读取服务」，把 `infra_options` 表包起来并做启动期加载。

## 第四批：转发面，等 relay 管线

以下整块依赖 relay 基础设施（relaykit DTO、`RelayInfo`、渠道适配器、SSE），**在 Gateway 的转发链路打通之前不动**：

`channel_affinity.go`（942）、`channel_select.go`（401）、`quota.go`（500）、`text_quota.go`（511）、`tiered_settle.go`（263）、`billing*.go`、`token_counter.go`（246）、`http_client.go`（434）、`task_polling.go`（869）、`provider_plugin*.go`（约 1,800）、`midjourney.go`（367）、`task_billing.go`（418）、`file_service.go`（533）等。

## 暂缓

| Service | 原因 |
| --- | --- |
| str.go | 152 行里只有 SundaySearch 有一处调用（OpenAI 音频适配器），AcSearch / InitAc / RemoveDuplicate **零调用**，属于死代码，不值得搬 |

| Service | 原因 |
| --- | --- |
| `provider_plugin.go` / `_login` / `_scheduled` / `_balance` | 插件系统整体不做，见工作区 AGENTS.md §4.2 |
| `codex_*.go` | Codex 渠道专用，不在首批供应商范围 |
| `waffo_pancake.go`、`epay.go` | 支付，暂不做 |
| `oauth_verification.go`、`codex_oauth.go` | OAuth 不在首批范围 |

## 约定

- 每个 Service 落 `Service/{Infra|Gateway}/` 下，命名空间跟目录走。
- 类注释标注 `/// 对应 new-api: service/xxx.go`。
- 未实现的分支抛 `NotSupportedException`，不静默通过。
- 纯函数放 `Util/`，不进 `Service/`。
- 完成一个就更新本表的「状态」列，并单独提交一次。
