# Rpg3x — Launch 与 Login

Unity 工程目录为 `client/`，版本 **2022.3.62f2**，入口场景 `Assets/Scenes/App.unity`。

旧 Lua DEMO 产品化迁移已建立专用开发 Agent，目标为保留旧 UI/玩法，以 C# 当前框架先完成本地版本，再接服务端。调用 `$rpg3x-migration`，或阅读 [迁移状态与工作队列](migration/STATUS.md)。下方说明的是当前已实现的 Launch/Login 基础，不代表旧 DEMO 全量迁移完成。

UIStudio 工程：[rpg3x](http://localhost:18091/studio/projects/p-5ad999ec-60a7-4ffe-865d-68eee8a5c6c9)。工程已验证绑定到本目录，身份文件为 `client/ProjectSettings/GameCLIProject.json`。设计版本 9，Launch 保留 SvStart v7；Login 已按最新要求调整为1080×1920竖屏界面，保留 Launch 完成后显示 Login 的连接。

## 经济系统

[经济循环设计](ECONOMY.md) · [产出数值](ECONOMY_BALANCE.md) · [开发计划与验收清单](ECONOMY_PLAN.md)

## 当前功能

- 保留 development 标准的 XApp → GamePlugin 启动机制、UISystem、独立本地框架包和 CLI 桥接。
- Launch 使用模板布局及动画，启动完成进入 Login。
- Login 使用旧 DEMO 背景、Logo和按钮素材，采用1080×1920竖屏；仅保留登录Button与服务器Dropdown。下拉选择支持本地记忆，12个区服仍为当前配置的演示数据。
- 旧工程没有的公告、用户中心、注销、修复、协议、适龄、退出和好友按钮均已删除；独立选区弹窗已替换为页内Dropdown。登录服务未接时显示反馈，不产生虚假的登录成功。
- 当前只安装 Login 业务系统；Launch 为启动组件。不安装 Master、Loading、Notice 或服务端协议。

## 配置与边界

`config/` 中的 Excel 是配置源；`tools/e2cs/` 导出配置类及 JSON，分别进入 `Assets/Scripts/Config` 与 `Assets/Data/Jsons/Excels`。FunctionSystem 表只注册 LoginSystem。UI 文案由 CommonText/Language 配置读取。

当前运行目标为 **Unity Editor、Local/Mono**。真实账号认证、网络区服、远程热更和 Player 配置打包尚未接入。用户选择保存在本项目 PlayerPrefs，不代表账号登录。

## 来源及差异

包来源与逐文件哈希见 `package-sources.json`，校验结果见 `package-verification.json`。本项目使用独立副本，未修改 development。目标框架仅有三处适配：未配置时不注册统计服务；旧 Text 模式屏蔽 TMP 专用类型；XEventModule.Active 增加重复激活保护。

模板冻结副本、生成输入、素材、绑定脚本、配置导出及检查记录位于 `runs/20261201-launch-login/`。这是最初标准模板接入的历史记录。当前登录页变更与原始素材映射见 `runs/20261201-login-legacy-ui/README.md`，通过CLI ugui生成并显式绑定原生Dropdown与VM。

## 验证与维护

运行验收及原始证据见 `runs/20261201-launch-login/acceptance/`。`architecture.json` 检查通过；`code-final.json` 的五个 OX007 命中是检查器未识别 Bind 生命周期所致，按规范保留生命周期方法在前；其余 review 项需结合本地 Editor 配置边界阅读。

旧空工程验收仅作为历史基线，见 `runs/20261201-launch-login/empty-project-baseline.md`，不代表当前业务验收。完整登录画面截图位于 `runs/20261201-launch-login/acceptance/login.png`，选区截图为同目录 `selector-first-group.png`。

`Rpg3xSetup.Build` 会重建空入口；`Rpg3xIntegration.QueueInstall/QueueConfigure` 为本次安装工具，可能覆盖资产/场景。不要对当前工程随意重跑。仓库 CLI 为 `client/Library/GameCLI/CLI/unity-cli.exe`，完整 UnityCLI 调用必须显式指定本工程 `--project`。


独立验收结果：本地 Launch 接口、启动最终交接、Login 选区及生命周期功能通过，编译/Console 零错误；已退出 Play 并清理临时探针，329 个冻结交付文件哈希一致。详见 [Launch 报告](runs/20261201-launch-login/acceptance/launch-report.md) 和 [Login 报告](runs/20261201-launch-login/acceptance/login-report.md)。通用预制比对零差异、绑定通过，但完整模板保真仍为 incomplete：字体/资源身份及全部动画曲线未覆盖；真实启动中间帧未捕获。

当前登录UI以 [1080×1920竖屏修正](runs/20261201-login-portrait/README.md) 的交付与验收为准；横版与首次接入报告仅为历史基线。
