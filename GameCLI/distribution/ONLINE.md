# GitHub 在线安装

唯一面向使用者的安装入口是 `Install-GitHub.ps1`。程序、运行时、Unity 依赖、工具和标准模板库由脚本直接从 GitHub Releases 获取，不要求使用者下载离线包。数据库和 Unity 工程属于接收方，彼此独立。

## 前提与数据库

- Windows x64、PowerShell 7、Git、.NET 8 Runtime 和 .NET SDK 8 或以上。
- PostgreSQL 16，创建一个空的独立数据库和专用账号；不连接发布者的数据库。
- Unity 2022.3.62f2 与 Codex 按需安装并自行登录／授权。

在接收方 PostgreSQL 的 psql 中执行：

```sql
CREATE ROLE gamecli_app LOGIN;
\password gamecli_app
CREATE DATABASE gamecli OWNER gamecli_app;
```

克隆仓库后，将 `database.env.example` 复制到自己的 `database.env`，填写连接参数。配置中不含发布者密码；不要把填写后的配置提交到 GitHub。

## 在线安装命令

```powershell
pwsh.exe -File GameCLI/distribution/Install-GitHub.ps1 `
  -Destination D:\GameCLI `
  -DatabaseConfig .\database.env `
  -Version v0.1.0-20261130
```

脚本从固定 Release 下载五个组件，检查文件大小、压缩包 SHA-256、解压路径和所有文件哈希，再初始化独立数据库并回读校验。包含 84 个模板（79 个可见、5 个已废弃隐藏）、456 个历史版本、2,251 个关联资源及 16 份配置表。保留源码包与已发布标准动画，不导入生产项目、聊天、候选草稿或机器绑定。

目标目录已存在时停止；已有不同模板库时拒绝覆盖。同一安装初始化中断后，修正数据库配置并运行目标目录中的 `Install.ps1 -DatabaseConfig ...` 重试，不需要重新下载。此脚本是内部初始化阶段，不是另一种离线安装渠道。

## 启动、Codex、Unity

```powershell
pwsh.exe -File D:\GameCLI\Start.ps1
pwsh.exe -File D:\GameCLI\Verify.ps1
```

网页地址为 `http://127.0.0.1:18091/studio`。端口可通过两个脚本的 `-Port` 指定；可信局域网访问用 `Start.ps1 -Lan`。当前采用本机操作身份，不应作为具备多人独立登录的公网服务部署。

Codex 由接收方登录；安装时传 `-RegisterCodex` 注册 MCP，然后重载 Codex 并验证 `gamecli_ui_open` 和设计聊天。

Unity 工程关闭后执行：

```powershell
pwsh.exe -File D:\GameCLI\Install-Unity.ps1 -UnityProject D:\Projects\MyGame
```

会合并固定版本框架、桥接、UGUI 导入器、DOTween、LitJson、WidgetGenerator 和官方 Unity 包依赖；发现已有不同文件／版本即停止。官方包首次解析需要 Unity Package Registry 网络。不会覆盖业务场景、复制原项目 ID。再在 UIStudio 创建项目并绑定接收方 Unity 工程；按 `GameCLI/skills/oathx/framework/SKILL.md` 初始化入口和验收。

## 一致性与验收

固定 Release 中的模板、工具、框架和文件哈希，而非自动安装 main 的最新开发状态。新版本使用新的 Release、新安装目录和备份后的独立数据库，不覆盖式升级。

发行前已验证独立数据库导入／回读、重复导入、覆盖拒绝、网页接口、新项目保存和预编译代码分析器。验证目标 PostgreSQL 为隔离的 18，源快照为 16.15；接收方 PostgreSQL 16、Unity 编译／Play 与 Codex 登录仍须实际验收。文件一致不等于外部设备运行已经验收。

发布后也已完成真实 GitHub 下载及安装测试，见 [在线安装验证记录](VALIDATION-GITHUB-20261130.md)。

## 发布者

`Build-GitHubRelease.ps1` 将已校验的内部快照拆成 GitHub 在线组件，并生成 `online-release.json`。只向 Releases 上传六个文件（清单和五个组件）；不再向使用者交付整套离线 ZIP。发布必须使用不可变版本标签，禁止覆盖既有 Release 资源。
