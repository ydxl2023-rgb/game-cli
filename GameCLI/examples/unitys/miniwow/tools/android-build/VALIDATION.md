# Android 配置与构建验证（2026-12-02）

当前最新 APK 已一并修复登录后 JSON 裁剪异常、地图返回入口、集结出战键、三路战斗与结算适配。由 miniwow 自带 Oathx 窗口相同的 BuildBundles 入口生成，已覆盖安装到 MuMu，实际通过登录、集结、开战、Boss、结算与返回村庄。最新包为 197,508,884 bytes，SHA256 为 `dad3a4e0a51ada19767a1fd9d6214b3089a7466ba7c7eb5f5b0a4ee1c5c884e5`；BuildReport 为 Succeeded，0 errors、0 warnings。见 [战斗视口与最新产物复测](battle-viewport/README.md)。

之前版本的独立排查证据继续保留：[探索返回复测](explore-return/README.md)、[MuMu 登录原因与复测](mumu-diagnosis/README.md)。下文为首轮构建的历史记录；文件哈希、存档变化与最新设备结果以本次战斗视口记录为准。

## 首版产物（历史记录，已由修复包替换）

- 原路径：`client/Android/1.1.0.1/install/1.1.0.1.1.1.apk`；原 APK 现备份于 `tools/android-build/mumu-diagnosis/original-installed.apk`。
- 大小：182,288,941 bytes（约 173.84 MiB）。
- SHA256：`1478acdac10468b08fa2579269b7268b89fab767cf0a54fa44a4f9c53c9f96fb`。
- 包名 `com.gamecli.miniwow`；versionName `1.0.0`；versionCode 1。
- 最低 SDK 23，目标 SDK 33；包含 `arm64-v8a` 和 `armeabi-v7a` 的 `libil2cpp.so`。

## 实际验证

- 最终 Unity BuildReport：Succeeded，0 errors、0 warnings，增量重试用时约 27.4 秒。`totalSize` 包含构建过程中统计的其他文件，不等于最终 APK 大小；APK 大小以文件实际长度为准。见 `build-report.json`。
- APK 签名验证通过 v1、v2；证书主体是 Android Debug。apksigner 对两个 META-INF 元数据条目给出常规 JAR 覆盖范围提示，完整输出保存在 `apk-signature.txt`，不将其描述为无提示。
- `aapt dump badging` 确认包名、版本、SDK、应用名和两个 CPU 架构，见 `apk-badging.txt`。
- 清单共有 19 个条目、1,522 个资产路径；44 个配置 TextAsset 与 34 个 Widget prefab 无缺失；StreamingAssets 文件大小与清单一致，见 `bundle-audit.json`。
- APK 实际包含全部 18 个产品 Bundle 和双架构 IL2CPP 库，见 `apk-audit.json`。
- 用 UnityPy 合并并读取 APK 中的 `sharedassets0.assets.split*`，定位实际打包的 XAppConfigure。Player 未保留完整自定义类型树，因此按已核对的声明顺序解码字段前缀：bundleSource=1（Bundle），自动释放 60 秒；原始对象包含 `miniwow_config`，不含 `Assets/Data/Jsons`。完整结果及读取限制见 `player-config-audit.json`。
- 构建结束后 XAppConfigure 恢复 Local / `Assets/Data/Jsons`，Library 中无待恢复配置备份；GameCLIProject.json 的两项身份未修改。
- 编辑器 Local 启动回归：登录页 Ready，恰好一个 UILogin，开始按钮可见，Launch 隐藏，无 Console error。后台等待帧末时曾观察到 Waiting；通过 UnityCLI 聚焦 Game View 后正常完成。见 `editor-local-startup.json`、`editor-local-errors.json`。未点击开始或重置产品存档。
- 全项目业务手写源码的编码规范、系统依赖静态检查通过，分别见 `code.json`、`architecture.json`；Editor 工具和框架并不在这两个检查器的完整覆盖范围，另经 Unity 编译与实际 Android 构建验证。
- 最后追加的证书路径规范化与最终报告记录逻辑位于 Editor 工具中，已重新编译并检查 Console；APK 中运行时代码与成功构建一致。

## 修复记录与边界

- 首轮构建在最后的 Gradle 签名失败：全局 debug.keystore 的 HmacPBESHA256 与 JDK 11.0.2 不兼容。已保留原证书，为 miniwow 单独生成 JKS 调试证书后重试成功。
- 构建器原先忽略 BuildReport 结果，会在 Player 失败后返回输出路径。已修正为失败抛出异常，并修正 activeBuildTarget 的平台切换判断。
- 资源构建仍沿用现有 Oathx 构建器，没有替换资源加载框架、安装远程服务或复制参考工程业务。
- 首轮构建时 ADB 无已连接设备。后续已连接 MuMu 并完成进入游戏复测；物理真机和完整玩法仍未验收。Editor 登录成功与包内容检查不能代替 Android 运行。
- 本次未生成 AAB、未创建正式发布证书，也未执行商店上架验收。
- Windows 窗口查看插件缺少 `@oai/sky` 运行依赖，未取得打包窗口截图；实际构建与检查通过 UnityCLI、Unity 构建器和 Android SDK 工具完成。
