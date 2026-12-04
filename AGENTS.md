# 后端协作指南 — BrainrotApi

## 适用范围

本文件适用于 `BrainrotApi.sln` 及其下全部项目。默认使用中文沟通，代码标识符沿用英文命名。修改前先查看 `git status --short`，保留已有未提交改动；围绕当前任务做最小必要修改，避免顺带重构、全库格式化或升级依赖。

工作区级的协作规则（默认只讨论方案、按轮次授权编码）在仓库根 `../AGENTS.md`，本文件只写代码风格与工程规范，两者同时生效。

## 项目定位

本仓库是 `../new-api`（Go + React 的 AI API 网关）的 **C# 渐进复刻**，目的是通过重写来理解该系统的运行机制，不是对外交付的生产项目。

- 复刻按**垂直切片**推进：一次只接一个页面或一组接口，接完能跑通再往下走；不追求一次对齐全部功能。
- 页面允许是空壳：前端先渲染，后端逐步补活，不阻塞。
- `../new-api/` 是**只读参照**，不改它的任何文件，也不引用它的测试。
- 判不准行为时读 Go 源码，不要凭印象设计。

## 项目结构

本项目把 `../new-api` 合并在一个进程里的两种职责**拆成两个宿主**，共享一个核心库。

| 项目 | 类型 | 职责 |
| --- | --- | --- |
| `BrainrotApi.Core/` | 类库 | **共享层**：数据库实体与仓储、常量、数据访问与 JSON 序列化约定、JWT 与用户上下文。不含任何 HTTP 宿主 |
| `BrainrotApi.Infrastructure/` | Web 宿主 | **管理后台后端**：用户、角色、菜单、配置等后台接口（对应 `new-api` 的 `/api/*` 管理面），以及 MVC 过滤器与请求响应对象 |
| `BrainrotApi.Gateway/` | Web 宿主 | **中转服务**：`/v1` 模型转发、渠道选择、计费（对应 `new-api` 的 `/v1/*` 转发面） |

```
BrainrotApi.Infrastructure ─┐
                            ├──→ BrainrotApi.Core
BrainrotApi.Gateway ────────┘
```

两个宿主**不拥有**自己的实体与仓储，只负责使用。

实体与仓储按**业务域**分组，业务域目录建在层内部，放在 `Core` 里共用：

```
BrainrotApi.Core/Data/
├── Entity/
│   ├── Infra/          管理后台的实体：UserEntity、UserSessionEntity
│   └── Gateway/        中转服务的实体
└── Repository/
    ├── Infra/          管理后台的仓储：UserRepository、UserSessionRepository
    └── Gateway/        中转服务的仓储
```

`Service` 同理，按业务域分目录，只是为了读代码时一眼看出这块属于哪边：

```
BrainrotApi.Infrastructure/Service/
├── Infra/              管理后台的服务：AuthSessionService、JwtService
│   └── Background/     管理后台的常驻任务：AuthCleanupService
└── Gateway/            中转服务的服务
```

- 常驻任务放 `Service/{域}/Background/`，继承 `BackgroundService`。**目录不要叫 `BackgroundService`**：命名空间与基类同名会遮蔽类型，基类必须全限定才能用。

- 业务域目录名固定为 `Infra`（管理后台）与 `Gateway`（中转），与两个宿主一一对应，也与 Go 的表名前缀一致：`infra_` → `Infra/`，`gateway_` → `Gateway/`。无前缀的四张表按语义定：`logs`、`subscription_plans` 归 `Gateway`（转发与计费），`casbin_rule`、`authz_roles` 归 `Infra`（权限）。新增业务时先判断它属于哪一边，再决定落哪个目录，不要新建第三类域。
- 命名空间跟着目录走：`BrainrotApi.Core.Data.Entity.Infra`、`BrainrotApi.Core.Data.Repository.Infra`、`BrainrotApi.Infrastructure.Service.Infra`。
- **不放占位文件**。空目录不提交，等第一个文件落到该业务域时再建目录。

- `Core` **不得**引用任何一个宿主；两个宿主之间**不得**互相引用。需要跨宿主共享的东西一律下沉到 `Core`。
- 两个宿主各自有自己的 `Program.cs`、`appsettings*.json`、`launchSettings.json` 和端口，互不依赖，可以单独启动。
- 目标框架 `net10.0`，可空引用类型与隐式 using 已开启；三个项目的公共编译属性集中在 `Directory.Build.props`，改框架或语言版本只改那一处。
- `Core` 因 `UserContext` 需要 `IHttpContextAccessor` 而引用了 `Microsoft.AspNetCore.App` 框架，这不是"把 Core 变成 Web 宿主"的许可：它依旧不许有入口点、不许 `UseRouting`、不许读环境变量决定监听地址。

## 技术栈（已定稿）

| 关注点 | 选型 | 落地位置 |
| --- | --- | --- |
| 日志 | Serilog，宿主编排；类库只依赖 `ILogger<T>` | 版本集中声明，装配在各宿主的 `Program.cs` |
| ORM | SqlSugar，`InitKeyType.Attribute` | `Core/Data/` |
| JSON | `System.Text.Json` 官方库，默认命名策略为**全小写下划线分隔** | `Core/Serialization/JsonSetup.cs` |
| 数据库 | PostgreSQL | 连接字符串 `ConnectionStrings:DefaultConnection`，实体与仓储在 `Core/` |
| 认证 | 服务端会话（`user_sessions`）+ JWT 作为载体，`users.auth_version` 做全量失效 | `Infrastructure/Service/Infra/AuthSessionService`、`JwtService` |

- 不引入参照项目没有的组件：保持这套最小栈，不要自行加 MediatR、AutoMapper、FluentValidation、Newtonsoft.Json。
- Serilog 只属于宿主。类库中出现 `Serilog` 命名空间即为违规，类库一律用 `Microsoft.Extensions.Logging` 抽象。

## 依赖与版本管理

采用 NuGet 集中包版本管理（Central Package Management）。

- **所有包版本只在 `Directory.Packages.props` 声明**。`.csproj` 中的 `PackageReference` 不写 `Version`，写了会报 `NU1008`。
- 新增依赖的顺序：先在 `Directory.Packages.props` 加 `<PackageVersion>`，再在需要的项目加 `<PackageReference>`。只加其一等于没加。
- 同一包在解决方案里只能有一个版本，不允许按项目分叉。
- 升级包时改 `Directory.Packages.props` 一处，并构建整个解决方案验证。
- `SqlSugarCore` 自带 `Npgsql 5.0.18`，本项目显式抬到 10.x。这是刻意的版本覆盖，不要"顺手对齐"回 5.x。
- 构建当前会报 `NU1902` / `NU1903`：`SqlSugarCore` 传递带来的 `MySqlConnector`、`SQLitePCLRaw`、`System.Security.Cryptography.Pkcs` 有已知漏洞公告。本项目只用 PostgreSQL，这些驱动不会被加载。**不要用 `NoWarn` 静默掉**；要么保持可见，要么评估后升级，并在变更说明里记录取舍。

## 分层与代码约定

- 沿用 `Controller → Service → Repository → Entity` 分层。控制器只处理路由与参数，委托业务服务；业务编排放在 Service，数据库查询与持久化放在 Repository。
- **仓储方法一律以 `Get` 打头**，返回集合的也用 `Get`（`GetEnabledModelsByGroupAsync`、`GetByStatusAsync`、`GetAsync`），不用 `List` 前缀。单条与多条靠名字里的名词区分：`GetByKeyAsync` 返回一条，`GetByUserIdAsync` 返回一批。
- 空间与命名沿用参照项目的写法：文件范围 namespace、四空格缩进、周边代码的主构造函数注入风格。类型和公开成员用 PascalCase，参数和局部变量用 camelCase，异步方法以 `Async` 结尾。
- **目录名与命名空间一律用单数**：`Constant` 不是 `Constants`，`Entity` 不是 `Entities`，`Repository` 不是 `Repositories`，`Service` 不是 `Services`。新增目录时先对照这条。例外只有框架约定目录（`Properties/`、`bin/`、`obj/`）。
- `Util/` 只收**纯函数**：同样的输入永远同样的输出，不读配置、不碰 IO、不依赖实体。`PasswordHasher.Verify` 是标准例子。
- 凡是需要配置、要写响应、要访问数据库的，一律做成 Service 走 DI，不要进 `Util`。`SessionCookieService` 就是按这条从静态工具改成实例服务的。
- `Util` 是一个会自己长大的目录，新增内容前先问：它真的没有任何外部依赖吗？答不上来就做成 Service。
- 控制器是普通类，用主构造函数注入 Service，**不继承** `ControllerBase`；只有需要 `HttpContext` 等框架成员时才注入对应抽象。
- **控制器里注入的服务参数统一叫 `service`**，不要按类型再起名（`chatService`、`authSessionService`）。控制器只有一个服务时，多余的名字只是噪音。
- **只有注入两个及以上服务时，才按类型起名**（`userService`、`sessionCookieService`）。出现第二个依赖就是信号：要么这个控制器承担了过多路径，要么该拆到别的控制器。
- **方法名与路由段对应**：`[Route("v1/chat")]` 的控制器里，`[Route("completions")]` 对应方法 `CompletionsAsync`，不叫 `CreateAsync` 之类的通用动词。Service 的同名方法与控制器保持一致。
- 集合初始化优先用集合表达式 `[]`，目标类型明确时用 `new()`。
- 单语句分支可以不写大括号，与参照项目保持一致；出现续行或嵌套时必须补大括号。
- I/O 一律使用异步 API；新代码避免 `.Result`、`.Wait()` 等同步阻塞。正确处理 null，不用大量 `!` 掩盖可空问题。
- 中文 XML 文档注释不是可选项：公开类型与公开方法都要有 `<summary>`。日志文案与异常消息用中文。
- **类注释里不写构造函数参数的 `<param>`**。类型有七八个注入依赖时逐个写说明会把注释撑得很长，而构造函数签名本身已经说明了它依赖什么。普通方法的参数仍用 `<param>`。
- **`Core` 不提供依赖注入扩展方法**。两个宿主启动时需要装配的东西并不一致（管理后台要过滤器与后台服务，中转服务要转发管线与限流），所以各自的 `Program.cs` 自己注册，沿用 `RegisterServices` / `RegisterRepositories` 这类私有静态方法分组。`Core` 只放类型与静态工具，不提供 `AddCore()` 之类的统一入口。
- 生命周期约定：业务与仓储 `Scoped`，缓存与上游客户端 `Singleton`。新增注册时明确说明选这个生命周期的理由。
- 配置一律用强类型 Options 绑定：`AddOptions<T>().BindConfiguration("节点")`，类型定义在 `Core` 中（如 `JwtConfig`）。**不要**用 `configuration["Jwt:Key"]` 这种字符串索引。必需的键用 `Validate` + `ValidateOnStart` 在启动期失败，不留到运行期。
- 使用注入的 `ILogger<T>`，日志使用结构化参数，记录必要的标识与失败上下文。

## API 与响应契约

本项目有两套互不相同的契约，不要混淆。

**管理面 `/api/*`（`Infrastructure` 宿主，本项目定义）**

- 全部使用 `POST`，动作用路径段表达，不引入另一套 REST 风格：`add` / `modify` / `delete` / `info` / `list`，以及 `test`、`sync`、`export` 等领域动词。
- 控制器直接返回业务对象，由 `CustomResultFilter` 统一包装为 `BaseResponse<T>{ code, message, data }`。**不要手动重复包装**，也不要在控制器里自己拼 `code`/`message`。
- **响应成败由 `code` 表达：`0` 成功，非 `0` 失败**，失败码取与失败原因对应的 HTTP 状态码（400 参数不合法、500 服务端异常）。这是对 new-api 的刻意偏离——上游用 `success` 布尔，本项目换成数字码，前端按码分支。
- 异常由 `CustomExceptionFilter` 统一兜底，返回 `code = 500`，`message` 为 `Error: {原因}`。修改错误处理时同时核对业务结果与 HTTP 状态码，不擅自改变调用方已经依赖的行为。
- 请求参数校验用 `System.ComponentModel.DataAnnotations` 的特性（`[Required]`、`[StringLength]`、`[Range]`）写在请求对象上，`ErrorMessage` 用中文。
- **模型校验失败不是异常，不会进 `CustomExceptionFilter`**。它由 `Filter/ModelStateResponseFactory` 接管（挂在 `ApiBehaviorOptions.InvalidModelStateResponseFactory` 上），返回 HTTP 400 + `BaseResponse{ code = 400, message = "错误1；错误2" }`。新增校验不要去异常过滤器里找。
- 该校验工厂是**实例服务**而非静态方法，从 DI 取实例。后续要做多语言时，在它的构造函数里加 `IStringLocalizer` 即可，调用方不用动。
- `CustomResultFilter` 只包装成功响应：已经封装过的值和非 200 状态码原样放行，避免把 401 / 403 / 400 伪装成 200 成功。
- 请求与响应对象放在 `Infrastructure/Object/DataTransfer/<域>/`，按模块聚合成一个文件；命名 `<动词><名词>Request` / `<名词>Response`，不带 `Dto` 后缀。展示模型放 `Object/View/`。
- **`BaseResponse<T>` 放在 `Core/Object/DataTransfer/`**，不放宿主。统一响应结构属于跨层契约，放 Core 是为了让任一宿主都能用；目前只有管理面在用它。
- 转发面的 DTO 放在 `Gateway/Object/DataTransfer/Gateway/`，与管理面各管各的。转发面**不套** `BaseResponse`，成功与错误的形状都跟上游走。
- 控制器放 `Infrastructure/Controller/`，类是 POCO，只做路由、参数与调用 Service，不写业务逻辑。
- 每个属性必须显式标注 `[JsonPropertyName("snake_case")]`，使用 `init` 访问器，字符串默认 `string.Empty`。`JsonSetup` 里的 `SnakeCaseLower` 只是兜底，**不能**因为存在兜底就省略标注：序列化契约要写死在类型上，将来换命名策略不改动已发布的接口。
- **实体、DTO、VO、配置类一律用 `record`，不用 `class`**。它们都是纯数据载体，`record` 自带值语义，也支持 `{ get; init; }` 属性访问器，写起来和 class 没差别。只有带行为的类型（控制器、服务、仓储、过滤器、异常）才用 `class`。
- **实体、DTO、VO 的属性一律用 `init`，不用 `set`**。对象构造完就该是只读的；确有必要可变时（例如 ORM 回写或框架要求），才用 `set`，并在注释里写明为什么。
- 字典的 key 不做命名转换（`DictionaryKeyPolicy` 保持默认），模型名、渠道名这类外部标识原样输出。
- 分页请求用 `Page` / `PageSize`，分页响应带 `Count`，命名与字段名沿用上游相同的拼写。

**转发面 `/v1/*`（上游契约）**

- 必须严格遵循 OpenAI / Claude / Gemini 的原始格式，**不得**套用 `BaseResponse` 外壳，也不得改写字段名。
- 成功、错误、流式（SSE）三种响应各有固定形状；上游返回什么形状就吐什么形状，只做必要的模型名与参数改写。
- 这一面不要用 MVC 过滤器体系包装，走独立的转发管线。

## 认证与权限

登录态是**服务端会话**，不是自足的 JWT。令牌只携带会话标识与两个版本号，每个请求都回表校验——这样改密码、改权限、踢下线能立即生效，而不是等到令牌过期。

| 层 | 位置 | 对应 new-api |
| --- | --- | --- |
| 令牌 | `Infrastructure/Service/Infra/JwtService` | `service/auth_token.go` |
| 会话 | `Infrastructure/Service/Infra/AuthSessionService` | `service/auth_session.go` |
| 表 | `Core/Data/Entity/Infra` 的 `UserEntity`、`UserSessionEntity` | `model/user.go`、`model/user_session.go` |
| 过滤器 | `Infrastructure/Filter/AuthenticateFilter` | `middleware/auth.go` 的 `authHelper` |

- 令牌 claims 固定为 `sid` / `uv` / `sv` / `token_use`，**不放角色、状态、分组**——那些每次从数据库取。签名密钥由 `Auth:SessionSecret` 经 HMAC 派生，不单独配置密钥。
- **认证与授权分离**，和 5-1 之后的 new-api 一致：
  - `AuthenticateFilter`（`Order = -1000`）只认人：解析令牌 → 校验会话 → 用户状态 → 写入上下文。**不做任何授权判定**。
  - `RbacAuthorizationFilter`（`Order = -900`）只判权：按 `role_id` 与路由查权限，对应 `RequireRoutePermission`。
- 不再使用等级比较（`users.role` 与 `role >= minRole`）。**`users.role` 是 Go 侧标注废弃的列，不映射**；授权只看 `role_id`，等级由 `infra_roles` 表推导。
- 两个过滤器必须成对挂载：只挂 `RbacAuthorizationFilter` 时拿不到 `UserId`，会直接返回 401，不会放行。
- `RbacAuthorizationFilter` 目前抛 `NotSupportedException`，等 `menus` / `roles` 表接入。未实现的校验必须显式失败。
- **改密码、改权限、禁用用户之后必须调用 `AuthSessionService.AdvanceUserAuthVersionAsync`**：`users.auth_version` 自增并吊销现存会话，旧令牌在下次请求时立即被拒。只改密码不调它，旧凭证会一直有效到过期。
- 密码只以哈希形式落库；不把密码、Token、Cookie、连接串中的秘密写进代码、文档、日志或样例数据。
- **密码校验必须用 bcrypt**（`PasswordHasher.Verify`），因为它要和 new-api 已存库的 `$2a$` 哈希对得上。不要换成 ASP.NET Core 的 `PasswordHasher<T>`——那是 PBKDF2，存量密码会全部失效。argon2id 哈希尚未支持，遇到时抛异常。
- 登录失败的原因对外统一文案（用户名或密码不正确，或用户已被禁用），不区分"账号不存在"和"密码错误"，避免账号枚举。
- `Auth:SessionSecret` 无默认值，缺失时启动失败。生产环境通过 `Auth__SessionSecret` 注入。

## 数据访问

- 数据访问使用 SqlSugar；客户端统一由 `SqlSugarSetup.GetClient(connectionConfig, logger)` 构造。连接配置直接用 SqlSugar 自带的 `ConnectionConfig` 作为 Options 类型，由 `SqlSugarSetup.ApplyDefaults(config, configuration)` 填充固定参数（`DbType.PostgreSQL`、`IsAutoCloseConnection`、`InitKeyType.Attribute`）。不要在业务代码里自行 `new SqlSugarClient`，也不要重复这些固定参数。
- 实体用 `[SugarTable]` / `[SugarColumn]` 显式声明表名与列名，不要依赖名称推断。
- **表名以 `../new-api/model/table_names.go` 为准**，不要按 GORM 默认复数推断。该文件用前缀区分归属：`infra_` 是账号与平台，`gateway_` 是转发业务；只有 `logs`、`casbin_rule`、`authz_roles` 刻意无前缀。改表名只改那一个常量文件。
- `IsNullable` 的判定：**默认 `true`**，只有两种情况写 `false`——Go 标签里有 `not null`，或者该列是主键（主键天然非空）。不要凭 Go 是不是指针类型来判，GORM 只有显式 `not null` 才建非空列。
- **实体属性一律非空**。可空性由 `IsNullable` 表达，不在 C# 类型上再加一层 `?`。
- **唯一例外是软删列 `DeletedAt`，保留 `DateTime?`**。NULL 表示未删除、有值表示删除时间，这是两种状态；写成非空 `DateTime` 后 C# 里 `== null` 恒为 false（CS8073），SQL 里也对不上 NULL，软删过滤会静默失效。
- 去掉可空的值类型用默认值兜底：`int` / `long` 为 0，`bool` 为 false，`DateTime` 为 `0001-01-01`。这意味着「未设置」与「零值」在 C# 侧不再可区分，判断前先确认业务允不允许。
- **json 列必须写 `IsJson = true`**，并给一个默认值：`JsonObject` 用 `new()`，`JsonArray` 用 `[]`，形状不定的用 `JsonNode?`。`ColumnDataType` 按 Go 标签里的真实类型写（new-api 是 `type:json`，不是 `jsonb`）。不写 `IsJson` 的话 SqlSugar 会把它当普通字符串处理，写入时多一层转义，读出来是带引号的字符串——TrollArchive 踩过这个坑。
- 复刻 `../new-api` 的既有表时**只做映射**：不改表结构、不改列名、不执行 Code-First 建表，也**不写 DDL**。表结构由 Go 版负责。只有本项目自建的、与 new-api 无关的表才允许进 `CodeFirst.InitTables<T>()`。
- 时间字段、软删标识（`del`）等约定沿用参照项目。
- 多表写入、扣费与结算的状态转换必须明确事务边界；使用事务时处理其失败结果。
- 连接字符串键名为 `ConnectionStrings:DefaultConnection`，环境变量覆盖为 `ConnectionStrings__DefaultConnection`。缺少该配置时启动即抛异常，不做静默降级。

## 与 new-api 对照（本项目的核心约定）

- 每个 C# 实现都要在代码注释里标注它复刻的 Go 位置，格式固定：

  ```csharp
  // 对应 new-api: controller/relay.go:73-270
  ```

  新增类时在类注释里写，改某个方法时在方法注释里写。没有对照标注的实现视为未完成。
- 一个切片做完后，在提交说明里列出本次复刻覆盖的 Go 文件与行号范围。
- 允许简化：协议里的长尾分支、异常补偿、审计日志可以先不做。**不允许**静默改变语义——简化了就在注释里写明简化点与被省略的分支。
- 计费、扣费、退款这类涉及钱的逻辑不做"看着对"的实现：要么按 Go 版逐支复刻，要么明确标注为未实现并抛异常。

## 构建与运行

以下命令在仓库根目录（`BrainrotApi.Backend/`）执行：

```powershell
dotnet restore BrainrotApi.sln
dotnet build BrainrotApi.sln --no-restore
```

当前阶段不需要启动，以下命令留作备查：

```powershell
# 管理后台
dotnet run --project BrainrotApi.Infrastructure/BrainrotApi.Infrastructure.csproj

# 中转服务
dotnet run --project BrainrotApi.Gateway/BrainrotApi.Gateway.csproj
```

- 端口与环境以各项目的 `Properties/launchSettings.json` 为准；OpenAPI 只在 Development 映射。
- 需要真实上游联调时，用环境变量注入密钥，不写进 `appsettings*.json`。
- 本地要对照 Go 版行为时，单独起一个 `../new-api` 实例，把它的端口作为对照项；不要把两个服务指向同一个数据库做写操作。

## 提交规范

**每次改动完成后必须提交一次**，不要攒着。提交信息用中文，类型前缀固定为以下五种：

| 类型 | 用在哪 |
| --- | --- |
| `feat:新功能` | 新增能力，比如加入了登录接口 |
| `fix:修复bug` | 修正错误行为 |
| `chore:杂活` | 删注释、调整行、格式化代码之类 |
| `breaking:破坏性更新` | 改了对外契约或既有调用方必须跟着改 |
| `docs:文档改动` | 只动文档 |

- **一个改动一次提交**：加了三个新功能就写三条 `feat:`，修了两处 bug 就写两条 `fix:`。不要把多个改动塞进同一条提交。
- 跨类型的改动必须拆开：比如「新增接口 + 顺手删了旧注释」要拆成 `feat:` 和 `chore:` 两条。
- 说明写**改了什么**，原因留在代码注释里。

## 验证与交付

- **当前阶段只要求编译通过**：`dotnet build BrainrotApi.sln` 无错误即可。不启动宿主、不发 HTTP 请求、不做运行时验证。项目还没到能跑的阶段，跑起来的结论也没有意义。
- 涉及跨项目契约、解决方案或依赖变更时构建整个解决方案。
- 当前没有自动化测试套件，也不新增测试。不把 `dotnet test` 无测试执行的结果表述为测试通过。
- 不修改或提交 `bin/`、`obj/`、`.idea/`、运行日志和本地配置等生成或私有文件。
- 完成后检查 diff，说明变更内容与构建结果；不声称做过未执行的验证。
- 明确规定不做的事：不引入参照项目没有的框架（AutoMapper、MediatR、FluentValidation 等），不为此项目补 Docker、CI、发布脚本，除非本次任务明确要求。
