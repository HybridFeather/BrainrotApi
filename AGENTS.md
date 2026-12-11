# AGENTS.md — BrainrotApi 解决方案

本文件适用于 `BrainrotApi.sln` 下的**全部项目**，写的是跨项目通用的东西：定位、分层、构建、提交。

单个项目的细节规范在各自的 `AGENTS.md` 里，改动某个项目之前先读它：

| 项目 | 规范文件 |
| --- | --- |
| `BrainrotApi.Console` | [`BrainrotApi.Console/AGENTS.md`](BrainrotApi.Console/AGENTS.md) |

---

## 项目定位

本仓是 [`../new-api/`](../new-api/)（Go + React 的 AI API 网关）的 **C# 复刻**，目的是通过重写理解它的运行机制，不是对外交付的生产项目。

- 按**垂直切片**推进：一次只接一个页面或一组接口，跑通再往下走，不追求一次对齐全部功能。
- 页面允许是空壳：前端先渲染，后端逐步补活。
- `../new-api/` 是**只读参照**，不改它的任何文件，也不引用它的测试。
- 判不准行为时读 Go 源码，不要凭印象设计。

---

## 解决方案结构

| 项目 | 类型 | 职责 | 本地地址 |
| --- | --- | --- | --- |
| `BrainrotApi.Console` | Web 宿主 | 管理后台后端，配套前端 `Brainrot-Console` | `http://localhost:5297` |
| `BrainrotApi.Admin` | Web 宿主 | 管理员后台后端（脚手架，尚未开始） | `http://localhost:5133` |
| `BrainrotApi.Gateway` | Web 宿主 | 中转服务：`/v1` 模型转发、渠道选择、计费 | `http://localhost:5153` |
| `BrainrotApi.MockAi` | Web 宿主 | 模拟上游，供转发链路联调 | `http://localhost:5154` |
| `BrainrotApi.Core` | 类库 | 共享层：实体、仓储基类、常量、序列化约定、安全组件 | — |

依赖方向是**单向**的：每个宿主都依赖 `Core`，**宿主之间不互相引用**。需要在两个宿主间共享的代码下沉到 `Core`，不要在宿主里复制粘贴。

`Core` 不含任何 HTTP 宿主代码，也不对外暴露控制器。

---

## 跨项目约定

- **目标框架与语言特性**统一在 `Directory.Build.props`：`net10.0`、`Nullable`、`ImplicitUsings`、`LangVersion=latest`。不在单个 `.csproj` 里重复声明，需要例外时才覆盖。
- **包版本**统一在 `Directory.Packages.props`（中央包管理），项目文件里只写 `<PackageReference Include="..." />`，不写 `Version`。
- **构建**：`dotnet build BrainrotApi.sln`。提交前必须能编过。
- **数据库**：本地 PostgreSQL `localhost:7721`，库名 `brainrot`。表结构由 `DatabaseInitializer` 在**开发环境**启动时按实体建出来，生产环境不自动建表。
- **不新增项目**：确实需要新宿主或新类库时先讨论，不要顺手拆。

---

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
- 提交信息用中文写，代码标识符保持英文。
- 一次提交含多类改动时，标题取最主要的一条，其余在正文里逐行写 `type: 描述`：

  ```text
  feat: 补齐账户与订阅接口

  feat: 新增 AccountController 与 user/status
  fix: 控制器路由改为显式声明 api/v1 前缀
  docs: 补充仓储与 DTO 规范
  ```

- 描述写清「改了什么」，不要写「修复 bug」「优化代码」这类看不出内容的空话。

---

## 相关文档

| 文件 | 内容 |
| --- | --- |
| [`../AGENTS.md`](../AGENTS.md) | 工作区级协作方式 |
| [`MODULE_TASKS.md`](MODULE_TASKS.md) | 模块推进清单 |
| [`GATEWAY_RELAY_REPORT.md`](GATEWAY_RELAY_REPORT.md) | 转发链路实现报告 |
| [`../BrainrotApi.Frontend/Brainrot-Console/AGENTS.md`](../BrainrotApi.Frontend/Brainrot-Console/AGENTS.md) | 配套前端规范 |
