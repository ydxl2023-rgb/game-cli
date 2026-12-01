# Rpg3x 空工程

Unity 打开目录：`client/`，版本 **2022.3.62f2**。入口场景：`Assets/Scenes/App.unity`。

## 保留内容

- development 当前工作树的七个 Oathx gamecli 分支包及必要依赖，均为独立文件副本。
- XApp、XLauncher、GamePlugin、UI 资源加载、UISystem 分层、相机与 EventSystem。
- 本地 Mono 启动配置、URP 配置、UnityCLI Editor 桥接和 WidgetGenerator。

## 空工程边界

无业务 System、Entity、VM、UI 页面、业务配置表、RPC 注册、登录流程、远程热更或服务端内容。基础框架中的 UISystem 等基础设施保留。启动完成后隐藏 Launch，显示空白相机背景。

`XAppConfigure` 只注册 GamePlugin，采用 Local/Mono，关闭热更、远端存档同步与启动清档；服务地址和 appId 均为空。产品名称、公司名称和应用标识独立于 development。

## 来源和必要差异

参考 development 的 XApp → XPluginManager → GamePlugin 生命周期；UI 使用 ResourceConfigure、XRes 和 UISystem.Startup/Shutdown。GamePlugin 只安装 UI 基础设施，不读取业务配置，不装配业务系统。

包来源、SVN URL/revision/工作树状态、逐文件哈希见 `package-sources.json`。这是当前工作树快照，不是新 SVN checkout；未复制 VCS 元数据或缓存。

`package-verification.json` 记录复制后核对：源工程未变化；目标 Core 的 XApp.InitAppTracking 增加配置判断，仅在 appId 和 versionAPI 均配置时注册统计服务，防止空工程发送统计请求。此外，WidgetMetadataPrefabGenerator 对 SyncTextMeshPro 的引用按 USE_OLD_TEXT 条件编译，修复旧版 Text 模式下的编辑器编译错误。这两处差异仅存在于 rpg3x。

CLI 桥接独立复制自 development manifest 指定的本地来源，目标 manifest 不指回外部工程。WidgetGenerator 在 Library 隔离目录重新构建，以 Unity PluginImporter 配置 RoslynAnalyzer，不复制原工程异常 meta。

## 工具与复建

`Rpg3xSetup.Build` 使用 Unity Editor API 重建最小入口和配置，会替换入口场景；后续有场景编辑时不要随意重跑。

仓库 CLI：`client/Library/GameCLI/CLI/UnityCLI.exe`（本机构建产物，不纳入源码）。完整 CLI 可使用已安装客户端，调用时必须显式指定本工程 `--project`。

## 验证

- 首次 Unity 导入、编译与入口生成：退出码 0，见 `setup.log`。
- 启动代码规范：`code-report.json`，零问题。
- 架构扫描：`architecture-report.json`，零问题、零业务系统。无系统时系统隔离规则无适用对象；不将其描述成完整业务验收。
- Unity 生成器真实 VM 属性探针通过，已由 AssetDatabase 删除探针及 meta；场景单一 XApp/UI/EventSystem、序列化引用和零缺失脚本检查通过。
- CLI 连通成功；两次 Play Mode 均到达 `Game entry ready: no business systems installed.`，Launch 隐藏、Console 错误 0；结束于编辑模式。
- 实际运行日志：`client/Library/runtime-editor.log`（两次就绪记录）；截图：`client/Library/rpg3x-ready.png`；运行层级：`client/Library/runtime-hierarchy.json`；错误报告：`client/Library/error-console.json`。桥接 Console 未返回就绪日志，因此就绪判断以 Editor 原始日志和 Launch 隐藏状态为依据。
- 验证范围为 Editor Local；未验证 Player 打包发布。

未创建 Studio 绑定，不复制其他工程的 GameCLIProject.json。
