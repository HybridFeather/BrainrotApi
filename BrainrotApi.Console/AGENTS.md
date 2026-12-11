# AGENTS.md — BrainrotApi.Console

本文件适用于 `BrainrotApi.Console` 项目，是本项目唯一有效的规范文件。

## 目录落位

```
BrainrotApi.Console/
├── Controller/v1/         控制器：一个控制器一组路由，各自声明 api/v1 前缀
├── Service/               业务编排：校验、DTO↔VO 转换、抛业务异常
├── Repository/
│   ├── Gateway/           中转业务仓储：本宿主专用
│   └── Infra/             账号与平台仓储：本宿主专用
├── Object/
│   ├── DataTransfer/{域}/ 入参与响应 DTO，按业务域建文件
│   └── View/{域}/         出参 VO，按业务域建文件
├── Context/               请求级强类型上下文（UserContext）
├── Filter/                认证与校验过滤器
├── Util/                  纯函数工具
└── Program.cs             DI 注册与管线装配
```

**仓储归宿主所有**：Core 里那份是给 `AccessTokenResolver` 这类跨宿主代码用的历史包袱，`Core` 不再新增仓储。新查询写在本项目的 `Repository/` 下；宿主需要同一张表的不同查询时，各写各的，允许同名类各存一份。

## 命名约定

- **枚举一律以 `Enum` 结尾**：`TokenStatusEnum`、`UserStatusEnum`、`LogTypeEnum`。
- **枚举定义在 `Core/Constant/{域}Constant.cs`**，数值与 new-api 对齐，成员逐个写 `<summary>`。
- **每个枚举都保留 `Unknown = 0` 作为兜底**，用来承接脏数据或没写值的行。业务判断只认具体成员（`== Enabled`、`== Consume`），**不要拿 `0` 当有效值**，也不写 `if (status == 0)` 这种魔法数字。
- **目录与命名空间用单数**：`Constant`、`Entity`、`Repository`、`Service`、`View`。
- **DTO 文件按业务域命名**，不按功能命名：`DataTransfer/Key/Key.cs`、`DataTransfer/User/User.cs`，不是 `Overview.cs`、`KeyListResponse.cs`。
- **VO 同样按业务域建文件**：`View/Key/Key.cs`、`View/User/User.cs`。
- 类注释里**不写构造函数参数的 `<param>`**；普通方法的参数照写。

## DTO 与 VO 的边界

一句话：**DTO 是接口进出的外壳，VO 是外壳里装着的展示模型。**

| 归属 | 放哪 | 长什么样 |
| --- | --- | --- |
| DTO | `Object/DataTransfer/{域}/` | `SearchRequest`、`InfoResponse`、`AddRequest`、`OverviewResponse` |
| VO | `Object/View/{域}/` | `ApiKey`（列表行）、`OverviewSummary`、`TrendPoint`、`ModelUsageItem` |

判断方法：

- 名字里带 `Request` / `Response` → DTO。
- 名字里带 `Item` / `Point` / `Summary`，或者它就是表格的一行、图表的一个点 → VO。

另外两条硬规则：

1. **`list` 与 `info` 不共用一个类型**。要的字段不一样：`list` 只带表格展示的列，`info` 只带编辑表单回填的字段，谁都不做对方的超集。
2. **单对象响应平铺，不要多包一层**。`info` 直接返回 `{ id, name, group, … }`，不写成 `{ key: { … } }`。分页是例外，`{ count, list: VO[] }` 这层包裹是必要的。

## 标准写法

`KeyController → KeyService → TokenRepository → TokenEntity` 是本项目的**参考实现**。新增控制器、服务、仓储之前，先把这四个文件读一遍，按同一套写法来；出现分歧时以它们为准。

| 文件 | 要看什么 |
| --- | --- |
| `Controller/v1/KeyController.cs` | 控制器怎么摆：一个控制器一组路由、每个 action 对应一个路由段、入参出参都走 DTO |
| `Service/KeyService.cs` | 业务怎么排：校验与抛错的位置、DTO 与 VO 的转换点、当前用户从哪来 |
| `Repository/Gateway/TokenRepository.cs` | 仓储怎么写：查询自己加、写入复用基类、需要改单列就单独开方法 |
| `Object/DataTransfer/Key/Key.cs` + `Object/View/Key/Key.cs` | DTO 与 VO 各自的边界 |

这几条是从它身上提炼出来的，新代码逐条对照：

- **DTO 与 VO 分离**：控制器的入参与返回值一律是 `Object/DataTransfer/` 下的 DTO；VO 只作为 DTO 的属性出现，不直接出现在 action 签名上。
- **控制器不写业务**：action 只做 `=> await service.XxxAsync(request)`，不查库、不判状态、不拼响应。
- **需要改单列就单独开仓储方法**（如 `UpdateStatusAsync`），不要拿整行更新的 `UpdateAsync` 凑，更不要在 Service 里自己拼 SQL。
- **仓储方法只发一次 SQL，且一个仓储只对应一张表**。`Db.Queryable<T>()` 的泛型**必须是本仓储对应的那张表**，join 只用来过滤或补字段。查询结果通常投回本表实体；需要别的表的字段（例如套餐标题）时，直接 `Select` 成一个 VO，不要再开第二个仓储回查。示例：`ChannelGroupRepository.GetChannelGroupsByUserAsync` 投回渠道分组实体，`UserSubscriptionRepository.GetByUserAsync` 投成 `SubscriptionItem`；`ModelRepository.GetModelsByUserAsync` 投回模型实体。跨表链路不要单独建「聚合仓储」。
- **两张弃用表/列**：`gateway_abilities`（`AbilityEntity` 标了 `[Obsolete]`）与 `channels.models`（`ChannelEntity.Models` 已弃用）都不要再读写。渠道与模型的对应关系一律走 `gateway_channel_models`（`ChannelModelEntity`），账号分组与渠道分组的关系走 `gateway_user_group_channels`（`UserGroupChannelEntity`）。
- **链路过滤一律用 `inner join`**：每一环都必须存在才算有效数据，缺任何一环就不该出现。`left join` 在这里只会多出 NULL 行再被 `Where` 过滤掉，结果等价但更慢；只有「没有也要保留这一行」的场景才用 `left join`。
- **写入复用基类**：插入用 `RepositoryBase.InsertAsync`；确实要覆写（软删、局部更新）才 override，覆写的方法只写该改的列。
- **没有返回体的动作写 `Task`**：成功即返回，业务失败一律抛 `AuthException`，由异常过滤器兜底。
- **当前用户从 `UserContext` 取**，不直接读 `HttpContext.Items`。
- **不写字符串键的上下文**：要放请求级数据就做成 `UserContext` 那样的强类型上下文类。

## 认证挂载

`AuthenticateFilter` 没带凭据直接 401，所以**不全局注册**，按控制器挂：

```csharp
[Route("api/v1/key")]
[ServiceFilter(typeof(AuthenticateFilter), Order = -1000)]
```

需要登录态的控制器都要加这一行，同时确认 `Program.cs` 里登记过 `services.AddScoped<AuthenticateFilter>()`。

## 提交规范

走 Conventional Commits，只用这些 type：

| type | 用途 |
| --- | --- |
| `feat` | 新增功能 |
| `fix` | 修复缺陷 |
| `docs` | 文档变更 |
| `style` | 代码格式，不影响功能 |
| `refactor` | 重构，既不是新功能也不是修缺陷 |
| `perf` | 性能优化 |
| `test` | 测试相关 |
| `build` | 构建流程、依赖变更 |
| `ci` | CI 配置与脚本 |
| `revert` | 回滚 |
| `chore` | 杂项，不影响源码与测试 |
| `breaking` | 破坏性变更 |

- 格式 `type: 中文简述`，冒号后一个空格，句尾不加句号。
- 一次提交含多类改动时，标题取最主要的一条，其余在正文里逐行写 `type: 描述`。
- 描述写清「改了什么」，不要写「修复 bug」「优化代码」这类看不出内容的空话。