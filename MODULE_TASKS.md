# 业务模块迁移清单

跟踪把 new-api 的**业务处理链**迁移到 `BrainrotApi.Infrastructure` 的进度。

## 迁移单位

new-api 不按 controller / service / model 严格切分：一个业务能力的实现常常散在三个包里。所以这里的单位是**一个模块**：

```
路由注册 (router/api-router.go)
  → 处理函数 (controller/xxx.go)
    → 业务逻辑 (service/xxx.go)
      → 数据访问 (model/xxx.go)
```

一个模块 = 上述整条链。C# 侧仍然按 `Controller → Service → Repository` 分层落地。

## 已完成的地基

| 层 | 状态 |
| --- | --- |
| 数据层 | 41 张表的实体与仓储全部映射完毕 |
| 认证 | 会话签发/校验/吊销、访问令牌、登录接口、认证产物清理 |
| 响应与校验 | `BaseResponse` 包装、异常兜底、模型校验接管 |

所以难度主要由两件事决定：**是否依赖全局设置**、**是否依赖转发管线或第三方服务**。

## 难度标尺

| 标记 | 含义 |
| --- | --- |
| ★ | 只依赖已有实体与仓储，逻辑直接 |
| ★★ | 需要补少量配置项或写一个算法 |
| ★★★ | 需要先落地「全局设置读取」，或依赖一个外部服务（邮件、支付） |
| ★★★★ | 大件，跨多个子系统 |
| ★★★★★ | 依赖 relay 转发管线或插件系统，暂时做不了 |

## 已完成

| 模块 | Go 入口 | C# 落位 | 状态 |
| --- | --- | --- | --- |
| 登录与会话 | `controller/user.go` 的 `Login`、`controller/auth_session.go`、`service/auth_session.go`、`service/auth_token.go` | `Controller/UserController`、`Service/Infra/AuthSessionService`、`JwtService`、`SessionCookieService` | 已完成 |
| 认证产物清理 | `service/auth_cleanup.go` + `model/user_session.go` 的删除条件 | `Service/Infra/AuthCleanupService`、`AuthCleanupWorker` | 已完成 |

## 第一梯队：只依赖已有实体与仓储

| # | 模块 | Go 入口 | 规模 | 难度 | 状态 |
| --- | --- | --- | --- | --- | --- |
| 1 | 用户自助信息 | `controller/user.go` 的 `self` / `update` 系列，路由组 `/user` | 约 300 行 | ★ | 未开始 |
| 2 | 令牌管理 | `controller/token.go`、`model/token.go`，路由组 `/console/key`（10 个端点） | 540 + 500 行 | ★★ | 未开始 |
| 3 | 兑换码 | `controller/redemption.go`、`model/redemption.go`，路由组 `/redemption`（9 个端点） | 219 行 | ★ | 未开始 |
| 4 | 用户管理（管理面） | `controller/user.go` 的管理端部分，路由组 `/ops/user`（21 个端点） | 约 600 行 | ★★ | 未开始 |
| 5 | 签到 | `controller/checkin.go`、`model/checkin.go` | 54 行 | ★ | 未开始 |
| 6 | 分组信息 | `controller/group.go`、`service/group.go`，路由组 `/group` | 49 + 124 行 | ★ | 未开始 |
| 7 | 消费日志查询 | `controller/log.go`、`model/log.go`，路由组 `/log`（9 个端点） | 245 行 | ★★ | 未开始 |
| 8 | 两步验证 | `controller/twofa.go`、`service/twofa.go` | 197 + 61 行 | ★★ | 未开始 |
| 9 | 邮箱绑定 | `controller/email_binding.go`、`service/email_binding.go` | 108 + 194 行 | ★★ | 未开始 |

> 8 需要 TOTP（RFC 6238），.NET 没有内置实现。
> 1 和 4 在同一个 Go 文件里，按路由组切开迁移，不要整文件搬。

## 第二梯队：需要先补「全局设置读取」

`../new-api/setting/` 共 5,581 行，几乎所有管理面模块都读它。**这是第二梯队的总闸**：先做一个把 `infra_options` 表包起来、启动期加载、变更后刷新的设置服务，后面几项才动得了。

| # | 模块 | Go 入口 | 规模 | 难度 | 状态 |
| --- | --- | --- | --- | --- | --- |
| 10 | 全局设置读取 | `setting/`、`model/option.go` | 5,581 + 426 行 | ★★★ | 未开始（**前置**） |
| 11 | 系统设置接口 | `controller/option.go`，路由组 `/option`（19 个端点） | 426 行 | ★★ | 未开始 |
| 12 | 公告与状态 | `controller/misc.go`，根路径的 `/status`、`/notice`、`/about` 等 | 309 行 | ★ | 未开始 |
| 13 | 初始化向导 | `controller/setup.go`、`model/setup.go` | 43 + 50 行 | ★ | 未开始 |
| 14 | 性能指标 | `controller/performance.go`、`controller/perf_metrics.go` | 337 + 88 行 | ★★ | 未开始 |
| 15 | 系统信息 | `controller/system_info.go`、`service/system_instance.go` | 65 + 122 行 | ★★ | 未开始 |

## 第三梯队：大件

| # | 模块 | Go 入口 | 规模 | 难度 | 状态 |
| --- | --- | --- | --- | --- | --- |
| 16 | 渠道管理 | `controller/channel.go` 等 8 个文件，路由组见 `router/channel-router.go` | 约 6,000 行 | ★★★★ | 未开始 |
| 17 | 模型与供应商 | `controller/model*.go`、`controller/vendor_meta.go`、`controller/deployment.go`，路由组 `/models`、`/vendors`、`/deployments` | 约 2,000 行 | ★★★★ | 未开始 |
| 18 | 订阅与支付 | `controller/subscription*.go`、`controller/topup*.go`，路由组 `/subscription` | 约 2,500 行 | ★★★★ | 未开始 |
| 19 | 系统任务 | `controller/system_task*.go`、`service/system_task.go` | 约 800 行 | ★★★ | 未开始 |
| 20 | 排行榜与用量统计 | `controller/rankings.go`、`controller/usedata.go`、`service/rankings.go` | 20 + 116 + 537 行 | ★★★ | 未开始 |
| 21 | 访问令牌（PAT） | `controller/access_token.go`、`controller/permission.go`、`service/access_token_scope.go`，路由组 `/user` 下的令牌端点 | 约 900 行 | ★★★★ | 未开始 |
| 22 | 安全验证（step-up） | `controller/secure_verification.go`、`service/security_verification.go` | 168 + 636 行 | ★★★★ | 未开始 |
| 23 | 任务与 Midjourney | `controller/task.go`、`controller/midjourney.go`、`service/task_polling.go`，路由组 `/task`、`/mj` | 约 1,700 行 | ★★★★★ | 未开始 |

## 暂缓

| 模块 | 原因 |
| --- | --- |
| 转发链路 `relay.go`（952 行）与全部 `/v1/*` | 需要 relaykit DTO、渠道适配器、SSE，属于 Gateway 宿主，等转发管线立项 |
| 插件系统 `plugin_protocol*.go`、`task_plugin*.go`、`request_plugin.go` | 插件整体不做，见工作区 AGENTS.md |
| OAuth / 微信 / Telegram | `oauth.go` 586 行、`custom_oauth.go` 532 行，不在首批范围 |
| Passkey | `passkey.go` 566 行，不在首批范围 |
| Codex、Pricing、视频代理 | 专用渠道与长尾功能 |
| `service/str.go` | 152 行里只有 `SundaySearch` 有一处调用，其余零调用，属死代码 |

## 顺序建议

1. **令牌管理**、**兑换码**、**签到**、**分组信息** —— 都是小模块、只碰已有表，能快速把「路由 → Service → 仓储」的完整链路跑通一次
2. **全局设置读取** —— 做完这一项，第二梯队整批解锁
3. **消费日志查询**、**用户自助信息** —— 用户能感知的功能
4. 其余按第三梯队顺序推进

## 约定

- 控制器只做路由与参数，业务在 Service，SQL 在 Repository。
- 类注释标注 `/// 对应 new-api: controller/xxx.go:行号`。
- 未实现的分支抛 `NotSupportedException`，不静默通过。
- 完成一个模块就更新本表的「状态」列，并按模块单独提交。
