# Miniwow Android 打包

使用 miniwow 已安装的 Oathx `AssetBundle → Open → Build` 窗口，安装包仍由
`BundleBuilderEditorUtility.BuildBundles → GenericInstallPackage → GenericBuild` 生成。

Git 收录修复源码、构建配置、检查报告及文档引用的复测截图。APK、原始 PlayerPrefs、日志和修改前的本机备份保留在本地证据目录，文档中提及这些文件时不表示它们已随仓库发布。

## 测试包配置

- Unity：2022.3.61f1；Android，IL2CPP，ARMv7 + ARM64，最低 Android 6/API 23。
- 包名：`com.gamecli.miniwow`；版本 `1.0.0`，versionCode 1，竖屏。
- SDK：`D:/Android/android-sdk`；NDK r23b：`D:/Android/android-ndk-r23b`；JDK 11：`D:/Android/jdk-11.0.2`。
- `Assets/BuildInfo` 为现有窗口的配置文件。Development Build、Use Bundle、Copy To StreamingAssets 已开启；AAB、Only Bundle、Zip Hotfix Package、Clear Folders 关闭。
- 采用独立 JKS 调试证书 `%USERPROFILE%/.android/miniwow-debug.keystore`，alias 为 `androiddebugkey`，使用 Android 标准调试口令。原有全局 debug.keystore 保持不变。未创建发布证书；正式上架时另行配置真实公司包名、签名和目标 SDK。
- 安装包输出：`client/Android/1.1.0.1/install/1.1.0.1.1.1.apk`。
- `App` 和 `Home` 保持内置场景；HomeRuntime 仍使用现有 SceneManager 加法加载，不改变场景切换机制。

## 资源与启动

- `Assets/Data/Jsons` → `miniwow_config`，包含导表生成的 TextAsset；仍由现有 GamePlugin 批量加载、反序列化到 IConfigData 并登记 Excel。
- `Assets/Data/Config` → `miniwow_settings`，覆盖现有 Home.json 路径。
- `Assets/Data/Widgets/<系统>` → `miniwow_ui_<系统小写>`。
- `Assets/Data/Scenes/<组>` → `miniwow_scene_<组小写>`。
- 通过 AssetImporter 设置目录标签，资源 GUID 不变；依赖由 Unity BuildPipeline 收集。
- `Assets/link.xml` 保留通过反射发现的产品配置、实体、系统和 Widget，避免 IL2CPP 裁剪。
- Newtonsoft.Json 的 CollectionWrapper 泛型构造函数同样通过 link.xml 保留；遗漏时可能在登录后进入主场景触发 `JsonArrayContract.CreateWrapper` 异常。MuMu 复现与修复验证见 [进入游戏失败排查](mumu-diagnosis/README.md)。
- 探索地图的原返回箭头已绑定实际可见视口，避免 2400 高地图在 1920 高屏幕上裁掉退出入口；见 [探索返回排查](explore-return/README.md)。
- 集结面板、三路战斗与结算也已按实际安全视口适配，MuMu 已走通开战、Boss、结算和回城；见 [战斗视口复测](battle-viewport/README.md)。
- `MiniwowAndroidBuildProcessor` 在 Android Player 构建前临时把 XAppConfigure 切为 Bundle / `miniwow_config`，关闭热更新；构建完成或失败后恢复 Editor 原有的 Local / `Assets/Data/Jsons` 配置。中断恢复数据在 Library，工程身份文件不变。
- 本产品独立的 Oathx.Core 快照中，XApp 在资源初始化成功且 hotfix=false 时使用内置资源，不访问空的远程版本接口；资源索引初始化失败阻止插件启动。
- Oathx 构建器按 activeBuildTarget 正确切换平台，并检查 BuildReport：Player 失败时抛出构建失败，避免签名失败后窗口仍提示成功。此修复仅位于 miniwow 的独立框架快照。

## 操作

1. 在 Unity 中打开 miniwow，退出 Play Mode。
2. 初次配置或重新应用配置：`GameCLI → Android → Configure Oathx Build Window`。该操作会切换 Android 平台，并重新应用本文的测试默认值。
3. 打开 `AssetBundle → Open` 的 `Build` 页，按需修改版本。保留 Use Bundle、Copy To StreamingAssets，取消 Only Bundle。
4. APK 不勾选 Build App Bundle (AAB)；AAB 勾选该项。点击 Build。
5. 检查 Unity Console 和实际产物，窗口返回成功不能替代安装验证。

自动化配置沿用项目现有 InitializeOnLoad 请求模式：将 `configure` 写到
`client/Library/miniwow-android-build.request`。验证构建可写入 `build`，调用与窗口按钮完全相同的 Oathx 入口；它不是替代打包器。结果写到本目录 `result.json`。
写入 `inspect` 可记录 Unity 最终 BuildReport。报告在所有后处理结束后读取，不把 OnPostprocessBuild 回调期间的 Unknown 当作最终结果。

## 实施依据与验证范围

- 2026-12-02 已调用 UI Studio verified binding，核对两项工程身份。
- 运行 development `index_sources.py`，结果 stale，196 个变化。完整原始结果见 `source-drift.json`；未刷新无关源码的全局基线，也未声称全量逐行审阅。
- 核对实际参考方法：development GamePlugin.TryLoadAsyncConfiyFiles、XApp.DoCheckAppVersion、XRes.Initialize/LoadBundleAsync，以及 BundleBuilderEditorUtility.BuildBundles/GenericBuild。
- 沿用机制：配置入口决定来源 → XRes Bundle → 全部配置资产 → IConfigData → Excel；Oathx 窗口构建 Bundle、清单、StreamingAssets 和 Player。
- 必要产品差异：miniwow 是离线测试产品，不安装参考工程 SDK/RPC、远程版本或 CDN；构建时切换资源来源，平时保留 Editor Local 开发；仅修改 miniwow 的独立包快照。
- `before/` 保留此次修改前的应用配置、PlayerSettings、场景清单和 XApp 源码。
- 首轮实际构建完成 Player 与双架构 IL2CPP 编译，在签名时发现全局 debug.keystore 使用的 HmacPBESHA256 与 JDK 11.0.2 不兼容。原始失败摘要见 `first-build-editor.log`；使用独立的传统 JKS 调试证书修复，未覆盖全局证书。
- `code.json`、`architecture.json` 为全项目手写业务源码的原始静态检查报告，不覆盖全部 Editor 工具和框架实现；它们不代替 Player 编译与安装运行。
- 实际构建与运行结果另见本目录 `VALIDATION.md`，不得将“配置完成”当作“真机验收通过”。
