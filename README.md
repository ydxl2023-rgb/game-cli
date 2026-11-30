# GameCLI

从 GitHub 在线安装 UIStudio、标准模板库和 Unity 开发工具。安装器自动下载指定 Release 的组件并校验版本与 SHA-256，不需要手动下载、解压安装包。

## Windows 在线安装

准备 PowerShell 7、Git、.NET 8 Runtime 和 .NET SDK 8 或以上；在 PostgreSQL 16 中建立独立数据库及专用账号。Node.js 和应用依赖由安装器自动下载。

```powershell
git clone --depth 1 --filter=blob:none --sparse https://github.com/ydxl2023-rgb/game-cli.git
cd game-cli
git sparse-checkout set GameCLI/distribution
Copy-Item GameCLI/distribution/database.env.example database.env
# 编辑 database.env，填写你自己的新数据库连接信息。
pwsh.exe -File GameCLI/distribution/Install-GitHub.ps1 -Destination D:\GameCLI -DatabaseConfig .\database.env
```

安装固定使用 `v0.1.0-20261130`；切换其他发布版本时显式传 `-Version`，不会跟随 main 或 latest 自动升级。目标目录必须不存在，已有业务数据库不会被覆盖。

```powershell
pwsh.exe -File D:\GameCLI\Start.ps1
# 另一个终端：
pwsh.exe -File D:\GameCLI\Verify.ps1
```

打开 <http://127.0.0.1:18091/studio>。Codex 登录完成后，可在安装命令追加 `-RegisterCodex`。Unity 需自行安装和授权，基准版本为 2022.3.62f2。

[详细安装说明](GameCLI/distribution/ONLINE.md) · [仓库 Releases](https://github.com/ydxl2023-rgb/game-cli/releases)
