# Miniwow 启动变慢定位记录

2026-12-23。本次为诊断，未修改产品代码、场景、资源设置或个人存档；临时 Editor 工具已撤下。

## 已确认的耗时位置

原编辑器 PID 73852，日志为 `client/Library/GameCLI/ManorPlunderCheer/R4-editor.log`。
最后一次正常 Home 加载总耗时 5917.528 ms，其中 Deserialize 5236.819 ms、Integration 322.008 ms、资源集成 91.061 ms、线程等待 267.640 ms。
此前多次正常加载约 1.0–1.25 s。11578.688 ms 的另一条 Home 记录发生在脚本编译后的域重载期间，不作为正常进大厅样本。

进入 Play 的域重载为 6028 ms，其中编辑器程序集设置 2119 ms、恢复对象 Awake 2629 ms。
此前正常 Play 的域重载也常在 5 s 左右，并非此次才新增。
`EditorSettings.asset` 的 `m_EnterPlayModeOptionsEnabled: 0`，每次进入 Play 仍执行域重载。

## 重启后只读诊断

启用原生 Editor Profiler 时发生 Unity 原生崩溃，栈顶为
`profiling::BufferSerializer::AcquireNewBuffer → PerThreadProfiler::EmitUIEvents`。
此故障由本次采样触发，不可作为原先进大厅变慢的直接原因。
用户明确授权重启。原进程在执行 Stop-Process 前已退出；新 PID 40308，打开 App 场景，桥接恢复。
场景自动备份 `0.backup` 已保留，未保存或覆盖场景。

改用 Stopwatch 与 AssetDatabase，不启用 Profiler、不进入 Play、不启动业务。

- 第一轮 `GetDependencies`：1320.8523 ms。1165 个非场景、非脚本主资产读取合计 393.9734 ms，完整测量 1756.0405 ms。
- 最慢单项 Construction.anim：55.5703 ms，不能据其源文件约 8.9 MB 就认定它造成数秒阻塞。
- 依赖类型包含 355 张纹理、343 个 Mesh、66 个 SkeletonDataAsset、66 个 SpineAtlasAsset、37 个 prefab、21 个 AudioClip。
- 第二轮依赖发现 178.3069 ms；预读依赖后，通过 EditorSceneManager.OpenScene(Additive) 打开并关闭 Home 两次，Stopwatch 为 215.9081 / 78.3060 ms，均为 1367 个 Transform。
- 此后普通脚本重载为 1652 / 1446 / 1363 / 1921 ms，对象恢复 Awake 为 288 / 313 / 301 / 414 ms。

这些观察支持旧编辑器会话存在较大的额外恢复开销，场景还存在较宽的静态资源依赖。
但预读后的编辑器同步打开不能替代真实 Play Mode 异步加载，不得称为大厅已从 5.92 s 优化至 0.08 s。
尚未取得旧会话内部反序列化的逐调用证据，不能锁定某个资产、磁盘、GC、Spine 解析或内存泄漏为根因。
未实施关闭域重载、强制 GC、清空 Library 或修改资源引用。

配置加载历史独立 Player 配对中位约 1.91 s，异步比同步增加约 0.157 s，不能解释本次额外数秒。
来源为 `tools/performance/phase2-oathx/b23w/config/RESULTS.md`，不混为本次编辑器测量。

## 证据与范围

- `scene-load-history.json`：原日志 173 条 Home 加载记录的提取；包含重载样本，须结合 duringReload 与上下文区分。
- `assets-first-read.json`、`assets-and-scene.json`：实际 AssetDatabase 与 Stopwatch 输出。
- `serialized-dependencies.json`：静态 GUID 递归导航，不能替代 AssetDatabase 的完整依赖结果。
- `editor-at-profiler-crash.log`、`editor-after-restart.log`：原始日志，保留供未解决问题复查。
- `*.cs.txt`：已撤下的临时诊断工具来源，第一版曾因不存在 OpenPreviewScene 公共入口编译失败，已纠正后撤下。

读取了共享开发规范、源码学习入口及配置/框架章节；漂移检查仍为 stale，未刷新基线。
沿用 AssetDatabase 资源定位、EditorSceneManager 原生场景打开/关闭以及现有 UnityCLI，产品加载机制未替换。
本次没有新增独立工程或性能构建。原始日志及自动备份仍用于未解决问题，保留。
