# 新机器开发环境搭建

按顺序完成：获取仓库 → 安装 GameCLI → 连接项目数据库 → 接入 Codex 和 Unity → 从 CDN 获取原作资源 → 验收。以下以 `D:\sv_client` 为工作目录，所有命令使用 PowerShell 7。

## 1. 基础工具与仓库

- Windows x64、PowerShell 7、Git、Codex。
- .NET 8 Runtime 和 .NET SDK 8 或以上；只有较新 SDK 不代表已安装 .NET 8 Runtime。
- PostgreSQL 16，用于首次安装的独立空数据库。
- Unity：已有工程以 `ProjectSettings/ProjectVersion.txt` 为准；当前 Miniwow 为 **2022.3.61f1**，新工程的发行基线为 **2022.3.62f2**。
- 需要提取原作资源时安装 Python 3.12（下文使用 Windows `py` 启动器）。Node 运行时随 GameCLI 发行包提供。

```powershell
git clone https://github.com/ydxl2023-rgb/game-cli.git D:\sv_client\game-cli
New-Item -ItemType Directory -Path D:\sv_client\GameCLI-config -Force
Copy-Item D:\sv_client\game-cli\GameCLI\distribution\database.env.example D:\sv_client\GameCLI-config\database.env
```

接续产品开发需要完整仓库；已有 checkout 时先检查状态，不重复克隆或覆盖本地修改。

## 2. 安装 GameCLI

当前安装器会初始化模板库。先在本机 PostgreSQL 的 psql 中创建独立空库：

```sql
CREATE ROLE gamecli_app LOGIN;
\password gamecli_app
CREATE DATABASE gamecli OWNER gamecli_app;
```

编辑 `D:\sv_client\GameCLI-config\database.env`，填写此空库的连接参数，再执行：

```powershell
pwsh.exe -File D:\sv_client\game-cli\GameCLI\distribution\Install-GitHub.ps1 `
  -Destination D:\sv_client\GameCLI-runtime\v0.1.0-20261130 `
  -DatabaseConfig D:\sv_client\GameCLI-config\database.env `
  -Version v0.1.0-20261130 `
  -RegisterCodex
```

安装目录必须不存在。安装器从固定 GitHub Release 下载程序、运行时、工具、Unity 依赖和标准模板库，校验文件后导入空库。初始化中断时，修正配置后运行安装目录内的 `Install.ps1 -DatabaseConfig <配置路径>` 重试。

## 3. 选择项目数据库

**新项目**继续使用刚创建的数据库，在 UI Studio 创建项目。

**接续 Miniwow 等已有项目**需要连接原项目数据库，原设计与历史不会随标准模板库或 Git 仓库恢复。停止 GameCLI HTTP 服务及旧 MCP 连接，备份安装目录中的 `GameCLI\integrations\codex\.env.database`，再将已核实的原库连接配置复制到这个位置：

```powershell
$studioDatabaseConfig = 'D:\sv_client\GameCLI-runtime\v0.1.0-20261130\GameCLI\integrations\codex\.env.database'
$databaseBackup = $studioDatabaseConfig + '.' + (Get-Date -Format 'yyyyMMdd-HHmmss') + '.bak'
Copy-Item -LiteralPath $studioDatabaseConfig -Destination $databaseBackup
Copy-Item -LiteralPath D:\sv_client\GameCLI-config\existing-project.env -Destination $studioDatabaseConfig
```

`existing-project.env` 由项目管理者提供连接信息后在本机建立；填写 `PGHOST`、`PGPORT`、`PGDATABASE`、`PGUSER`、`PGPASSWORD`。经 SSH 连接时还需 `SSH_HOST`、`SSH_PORT`、`SSH_USER`、`SSH_PASSWORD`、`SSH_HOST_SHA256`；指纹必须核实，当前连接器要求 **64 位十六进制 SHA256**。

原库只切换连接，不运行 `Install.ps1` 或模板导入。远程模式运行不依赖本地 PostgreSQL。连接配置与备份保存在受限本机目录，不提交 Git。历史接入说明可在原机器的 `D:\sv_client\GameCLI-config\README.md` 找到，但新机器需使用自己的路径和连接配置。

## 4. 启动与 Codex

```powershell
pwsh.exe -File D:\sv_client\GameCLI-runtime\v0.1.0-20261130\Start.ps1
```

保持服务终端打开，另开终端检查：

```powershell
pwsh.exe -File D:\sv_client\GameCLI-runtime\v0.1.0-20261130\Verify.ps1
```

打开 [UI Studio](http://127.0.0.1:18091/studio)。接续已有项目时，核对原项目及设计内容是否存在。

Codex 已登录时复用登录；安装命令中的 `-RegisterCodex` 注册 `gamecli-ui-studio` MCP，重载连接后验证项目、模板读取和设计聊天。网页服务找不到 Codex CLI 时，在启动服务前设置 `GAMECLI_CODEX_BIN` 为本机可用的 Codex 可执行文件路径。

## 5. Unity 工程

接续 Miniwow 时，用匹配版本的 Editor 打开：

```text
D:\sv_client\game-cli\GameCLI\examples\unitys\miniwow\client
```

保留 `Assets`、`.meta`、`LocalPackages`、`Packages`、`ProjectSettings` 及 `GameCLIProject.json`。已有框架、Editor 桥接、UGUI 导入器和 WidgetGenerator 时直接验证，只补缺失组件。Unity 首次解析官方包需要 Unity Package Registry 网络。

全新且符合发行基线的 Unity 工程，关闭 Editor 后安装依赖：

```powershell
pwsh.exe -File D:\sv_client\GameCLI-runtime\v0.1.0-20261130\Install-Unity.ps1 -UnityProject D:\Projects\MyGame
```

脚本遇到版本或文件冲突会停止；已有 Miniwow 的 2022.3.61f1 工程不直接运行要求 2022.3.62f2 的整套安装器。

在 UI Studio 绑定本机工程路径。开发、同步或生成预制前，调用 `gamecli_ui_unity_binding(projectId, requireVerified: true)`，只使用返回的 Unity 路径，并核对 `ProjectSettings/GameCLIProject.json` 的 projectId 与 Unity UUID。迁移工程不能重建身份来替代原项目绑定。

完整 CLI 位于发行目录 `tools\legacy-unity-cli\UnityCLI.exe`；本仓库 CLI 与它的命令不同，按各自 `--help` 使用。新工程的入口初始化和缺失组件处理见 [framework skill](../skills/oathx/framework/SKILL.md)。

## 6. 从 CDN 获取原作资源

《小骑士冲冲冲》的静态资源直接按版本清单从 CDN 下载，再用现有脚本提取。旧 ZIP 或旧电脑导出目录可作为备份恢复方式。

- CDN：`https://res-xqsccc.hy11g.com/WeChat_106_Release`
- [已核对的版本清单](https://res-xqsccc.hy11g.com/WeChat_106_Release/StreamingAssets/DefaultPackage_106.202611191278.bytes)
- 清单 SHA256：`eaa96b988119465bf172a0527f3317897e44348f53c03c4461aefb1d831996c7`

以下命令在 Miniwow 根目录运行，以下载一个英雄 Bundle 为例：

```powershell
Set-Location D:\sv_client\game-cli\GameCLI\examples\unitys\miniwow
py -3.12 -m pip install --target research/python-libs UnityPy==1.25.4
New-Item -ItemType Directory -Path research/downloaded-bundles -Force
Invoke-WebRequest `
  -Uri https://res-xqsccc.hy11g.com/WeChat_106_Release/StreamingAssets/DefaultPackage_106.202611191278.bytes `
  -OutFile research/downloaded-bundles/DefaultPackage_106.202611191278.bytes
$manifestHash = (Get-FileHash research/downloaded-bundles/DefaultPackage_106.202611191278.bytes -Algorithm SHA256).Hash
if ($manifestHash -ne 'eaa96b988119465bf172a0527f3317897e44348f53c03c4461aefb1d831996c7') {
    throw '资源版本清单 SHA256 不匹配。'
}
py -3.12 tools/prebattle-fidelity/recover-assets.py `
  --manifest research/downloaded-bundles/DefaultPackage_106.202611191278.bytes `
  --base-url https://res-xqsccc.hy11g.com/WeChat_106_Release `
  assets_data_spines_hero_20027.bundle
```

将最后一行替换为同版清单中的资源名，可传多个名称；名称不带哈希。脚本下载前不需要手工拼接哈希文件名，下载后校验大小、MD5 和 CRC。

- Bundle 与来源校验记录：`research/downloaded-bundles/`。
- 提取资源：`extracted-resources/`，无 container 路径的对象进入 `_subassets/`。
- 在新资源目录执行；已有导出内容先备份，脚本会写入同名目标文件。

贴图、TextAsset 和对象结构按类型导出；JSON 结构不能直接当作 Unity prefab。继续按资源用途制作、绑定和验证。以上示例下载一个指定包，不是全量资源恢复；其他包及依赖按同版清单选择。2026-12-04 已实测上述清单和示例 Bundle 可下载且对应哈希匹配。

需要参考 C# 时，从热更新资源取得 DLL 后按 [代码恢复记录](../examples/unitys/miniwow/research/code-study/managed/MANAGED-REPORT.md) 用 ILSpy 导出；配置 JSON/SQLite 按 [配置恢复工具](../examples/unitys/miniwow/tools/config-study/README.md) 重建。资源下载与提取不等于取得原始 Unity 工程或服务端源码。

## 7. 验收

- `Verify.ps1` 通过，网页可读取模板及目标项目；原项目设计存在。
- Codex MCP 可读取项目和模板，网页设计聊天能返回结果。
- Unity 绑定为 `verified`，CLI 连接正确工程，编译完成且 Console 无错误。
- 简单模板完成 UGUI dry-run、生成、Widget 绑定和实际显示检查。
- 打开 Miniwow 的 `Assets/Scenes/App.unity`，Play 验证启动链。若工程关闭后台运行，测试时保持 Game 标签页在前台。
- 原作资源有版本、来源和校验记录；需要的反编译代码和配置可读取。

目标机器需重新执行这些检查。历史发行安装证据见 [在线安装验证记录](VALIDATION-GITHUB-20261130.md)。
