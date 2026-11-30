# GameCLI GitHub 在线安装

面向使用者的入口为 **[ONLINE.md](ONLINE.md)** 和 `Install-GitHub.ps1`。不需要手动下载或解压离线安装包。

```powershell
pwsh.exe -File GameCLI/distribution/Install-GitHub.ps1 -Destination D:\GameCLI -DatabaseConfig .\database.env
```

内部的 `Install.ps1` 负责下载完成后的数据库初始化，`Build-GitHubRelease.ps1` 负责发布者生成 GitHub Release 组件。它们不是面向使用者的离线安装方案。
