# `/v1` 转发面迁移评估

目标：把 `../new-api` 的 `/v1/*` 转发链路搬到 `BrainrotApi.Gateway`。
本文只做评估，不含改动。

## 一、规模

| 部分 | 文件 | 行数 | 说明 |
| --- | --- | --- | --- |
| `relay/` | — | **46,993** | 宿主内，含渠道适配器 |
| ├ `relay/channel/` | 164 | 23,188 | **41 家**供应商 |
| ├ `relay/requestplugin/` | 13 | 7,424 | 插件钩子，不做 |
| ├ `relay/common/` | 11 | 4,416 | `RelayInfo` 等上下文 |
| ├ `relay/helper/` | 9 | 2,232 | 请求构造与计费辅助 |
| └ `relay/` 根 | 22 | 约 5,700 | 各协议 handler |
| `relaykit/` | 97 | **29,363** | 独立 Go module，纯 DTO 与转换 |
| ├ `relayconvert/` | 61 | 20,801 | 协议互转 |
| ├ `dto/` | 27 | 5,601 | 各协议请求/响应结构 |
| └ `types/` | 8 | 781 | 错误类型与共用类型 |
| `tokenkit/` | 3 | 585 | 文本与图片 token 计数 |
| `middleware/` 相关 | 5 | 1,729 | `auth` 685、`distributor` 748、`rate-limit` 244 等 |

合计约 **7.9 万行**（不含 `service/`、`model/` 中被调用的部分）。

## 二、结构

`router/relay-router.go` 有 53 个路由注册点，8 个组：

| 路由组 | 用途 |
| --- | --- |
| `/v1/models` | 模型列表，按请求头判断协议（x-api-key → Claude、x-goog-api-key → Gemini、默认 OpenAI） |
| `/v1beta/models` | 原生 Gemini 协议 |
| `/v1beta/openai/models` | Gemini 的 OpenAI 兼容模式 |
| `/pg` | playground，内部调试 |
| `/v1` | **主转发面**：chat/completions、embeddings、images、audio、rerank、messages、responses |
| `/v1beta` | Gemini 生成 |
| `/mj`、`/:mode/mj` | Midjourney |

中间件链：`CORS` → `DecompressRequest` → `BodyStorageCleanup` → `Stats` → `RouteTag` → `TokenAuth` → 转发处理函数。

`TokenAuth` 承担协议嗅探：把 `x-api-key`（Claude）或 query 里的 `key`（Gemini）统一改写成 `Authorization: Bearer`，后续逻辑只认一种形式。

## 三、分层设计

```
relay-router.go          路由与鉴权
  → relay/*_handler.go   按协议拆的处理函数（chat / claude / gemini / embedding / audio / image / rerank）
    → relay/relay_adaptor.go   适配器接口
      → relay/channel/<provider>/   具体供应商实现
        → relaykit/relayconvert/    协议互转
        → relaykit/dto/             协议结构体
    → relay/helper/          请求构造、计费参数解析
    → relay/common/          RelayInfo（贯穿全链路的上下文）
```

关键观察：**`relaykit` 是独立 Go module，零宿主依赖**。它只有结构体定义与纯函数转换，可以机械翻译，也能并行推进。

## 四、C# 侧现状

| 项 | 状态 |
| --- | --- |
| `BrainrotApi.Gateway` 项目 | 只有 `Program.cs` 骨架，引用 Core |
| 相关实体与仓储 | **已有**：`gateway_channels`、`gateway_tokens`、`gateway_abilities`、`gateway_models`、`gateway_vendors`、`logs`、`gateway_quota_data` |
| HTTP 客户端 | 无（Infrastructure 里有 `AddHttpClient`，Gateway 没有） |
| SSE 流式 | 无 |
| 协议 DTO | 无（对应 `relaykit/dto` 5,601 行） |
| 协议转换 | 无（对应 `relayconvert` 20,801 行） |
| Token 计数 | 无（对应 `tokenkit` 585 行） |
| 全局设置与倍率 | 无（模型倍率、分组倍率都在 `setting/`） |
| 渠道选择 | 无（对应 `service/channel_select.go` 401 + `middleware/distributor.go` 748） |
| 计费与额度 | 无（对应 `service/quota.go` 500 + `text_quota.go` 511） |

## 五、阻塞项，按严重程度

**1. 全局设置（最硬）**

模型倍率、分组倍率、完成倍率、渠道配置全在 `setting/`（5,581 行）。没有它连一次扣费都算不出。这是转发面的前置，不是可选项。

**2. 协议 DTO 与转换（最大）**

2.6 万行。好在是纯机械翻译：编译通过就能确认大部分正确性，且不依赖运行期状态。

**3. 渠道选择**

`distributor` 决定请求打到哪个渠道，涉及能力表（`gateway_abilities`）、优先级、权重、分组、重试换渠道。我们表都有了，逻辑没搬。

**4. 计费**

属于「不能简化」的类别：预扣 → 结算 → 失败退款，错了就是静默扣错钱。

**5. Token 计数**

.NET 有 `SharpToken` / `Microsoft.ML.Tokenizers` 可用，不必手写 BPE。但 Go 版对不同模型家族用不同的编码，要逐一对齐。

## 六、建议的推进方式

不要整体搬。按能跑通的垂直切片走：

| 阶段 | 范围 | 前置 | 粗估 |
| --- | --- | --- | --- |
| 0 | 全局设置读取（`infra_options` + 倍率） | 无 | 3–4 人日 |
| 1 | `POST /v1/chat/completions` **非流式**，只接 OpenAI 与 OpenAI 兼容的 baseURL | 阶段 0 | 6–8 人日 |
| 2 | 同一条链路的 **SSE 流式** | 阶段 1 | 3–4 人日 |
| 3 | `GET /v1/models` 与 `/v1/models/:model` | 阶段 0 | 1–2 人日 |
| 4 | 计费：预扣、结算、失败退款 | 阶段 1 | 5–7 人日 |
| 5 | Claude 适配器（`/v1/messages`） | 阶段 2 | 4–5 人日 |
| 6 | Gemini 适配器（`/v1beta`） | 阶段 2 | 4–5 人日 |
| 7 | embeddings、rerank、audio、image | 阶段 4 | 各家 1–3 人日 |

阶段 1 结束时才算「第一次跑通转发」，前面都是地基。

`relaykit` 的 2.6 万行可以在阶段 0–1 期间并行翻译，不阻塞主链——它没有宿主依赖，能独立编译。

## 七、明确不做

| 范围 | 行数 | 理由 |
| --- | --- | --- |
| 38 家长尾供应商 | 约 1.9 万 | 只做 OpenAI / Claude / Gemini / 通用兼容 |
| `relay/requestplugin/` | 7,424 | 插件系统整体不做 |
| `relay/plugin_protocol.go` | 1,013 | 同上 |
| Midjourney、task、Suno、视频 | 约 6,000 | 任务系统不在首批 |
| WebSocket（`responses_websocket` 1,065） | 1,065 | 首批走 HTTP 与 SSE |
| `/pg` playground | — | 内部调试端点 |

## 八、风险

| 风险 | 说明 |
| --- | --- |
| `map[string]any` 泛滥 | Go 版 1,375 处。C# 必须用 `JsonNode`，不要为上游 JSON 造类型——这是最大的工期变量 |
| SSE 手写成本 | ASP.NET Core 没有 Gin `c.Stream` 那样的一行封装，要自己管 `Response.Body` 写入与 flush |
| 上游 quirks | 字段缺失、格式差异、错误码不同。**照抄 Go 版的特殊分支，不要自己发明** |
| 计费对不上 | 唯一硬红线。对不上宁可「只记录不扣费」 |
| 与 Core 的耦合 | 转发面要读 `Users` / `Tokens` / `Channels` / `Abilities`。这些实体另一个 agent 也在动，**注意 `IsNullable` / 属性类型的约定变更** |

## 九、和另一个 agent 的冲突面

`/v1` 域确实没被改动，路由与 handler 层面不会冲突。但共享层会：

- `Core/Data/Entity/Gateway/` 下的 `TokenEntity`、`ChannelEntity`、`AbilityEntity`、`ModelEntity`、`LogEntity`
- `Core/Data/Repository/Gateway/` 下对应的仓储

如果那边正在调整这些实体的字段类型或命名，转发面开工前应当先对齐一次，避免基于旧定义写出的代码要返工。

## 十、结论

**可以做，但不能一次做完。** 7.9 万行里真正绕不开的只有：

1. 全局设置（约 5,600 行，但只需搬倍率相关的部分）
2. `relaykit/dto` + `relayconvert`（2.6 万行，机械翻译，可并行）
3. OpenAI 与非流式的核心链路（约 4,000 行）
4. 渠道选择与计费（约 2,200 行，不可简化）

其余都是长尾。按阶段 1 的范围算，**单人约 3 周能跑通第一条 `POST /v1/chat/completions`**。
