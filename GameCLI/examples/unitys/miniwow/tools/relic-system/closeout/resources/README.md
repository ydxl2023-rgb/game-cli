# MW-079 资源开发自测

以下为修前报告。灰度绑定变更后的最终复查见 [依赖审计](postfix/audit.json) 和 [静态复核](postfix/static.json)。

本目录记录开发自测。正式验收状态由主流程单独维护。命令从 examples/unitys/miniwow 运行。

## 引用链

- 运行 python tools/relic-system/closeout/resources/check.py 生成 static.json 和三张源码引用表。扫描 Assets/Data 的 2982 个候选序列化资源，重点 20 个资源的 SHA256 在 source-hashes.csv。references.csv 的 574 条去重引用包含重点资源的出边及相关反向引用。未发现重点资源引用缺失的非内置 GUID。
- 当前 Relic 目录的 meta 尚未设置标签。按 MiniwowAndroidBuildSetup.AssignProductBundles 的 Widgets 子目录分组规则投影为 miniwow_ui_relic，序列化图直接依赖 miniwow_shared_fonts、miniwow_shared_particles、miniwow_ui_common 和 miniwow_ui_guide。图中未发现环或公共包反向依赖业务包。此图不包含引擎隐式依赖。
- 既有七份 bundle-dependencies.csv 均未含此新包，见 prior-reports.csv。原始来源清单 tools/relic-system/dependencies.csv 中 30 项无缺失和环。两类材料均不足以证明当前平台打包结果。

## 引用生命周期

GamePlugin.InstallUISystem 安装 GameUILoader 与 UIDefaultCacher。藏品页使用框架普通打开流程，未增加业务预加载。UIResourceManager.BeginLoad 统一地址并合并等待项，CompleteLoad 预留消费者引用和单个预加载持有者。Release 校验当前缓存对象身份，保留预加载下限。UISystem.LoadAsyncWidget 绑定模板到实例，过时请求释放已取得的引用。两个藏品页关闭时禁用 Widget 缓存，走 FinalizeCloseWidget、DestroyPage、ForgetPage，并释放对应模板。

UIRelicDraw.Unref 解绑视频回调、停止播放并清空屏幕纹理。GrowthPopupBackdrop 在禁用或销毁时释放截图，BuildingUpgradeEffect 禁用时回收渲染目标和特效舞台。以下快照仅验证采样时可观察的状态。

| Play 帧 | 状态 | 目标页面与模板 | 弹窗截图 |
|---|---|---|---|
| 13940 | 概率页 | 府邸、图鉴、探索各一，每个模板 1 个普通引用 | RelicPreviewPage 截图就绪，实例编号与纹理名对应 |
| 17196 | 关闭 | 全空 | 0 |
| 17434 | 重进 | 三个新页面实例，每个模板 1 个普通引用 | 0 |
| 17675 | 再关闭 | 全空 | 0 |

运行 python tools/relic-system/closeout/resources/check-live.py 复核四份原始快照。live.json 收录原路径、SHA256、程序集标识和帧号。两次关闭时目标缓存、模板持有者、场景 Widget、待加载和待打开队列、视频播放器及捕获目标均为空。重进时引擎模板实例 ID 可复用，结论仅涉及 UI 持有关系。四帧均无活动粒子，播放器采样时未播放，未覆盖动效或视频中断和原生显存回收。

## 重复预加载

RelicOwnershipCheck.Snapshot 仅读取游戏持有关系。隔离的 UIResourceManager 与 UIDefaultCacher 借用已加载的真实预制体，分别在两个打开帧、三个模板各调用 36 次预加载，共 216 次。每组 12 次带观察者的调用均收到原对象。独立引用计数从 1 到 2，两个普通加载后到 4，释放时回到 2，释放初始引用后保留 1，显式移除成功。游戏原缓存引用始终为 1。

PowerShell 7 运行 & ./tools/relic-system/closeout/resources/ColdLoad.ps1。cold.json 记录离线测试的输入哈希、临时二进制路径与 11 项结果。直接编译项目 UIResourceManager 和 UILoader，使用替身模拟引擎异步回调。120 个并发预加载请求只触发一次实际加载入口，40 个观察者收到通知。预加载下限、失效句柄、失败重试和关闭后的迟到回调均通过。此项不涉及设备 IO。

## Android AssetBundle 独立构建方式

RelicBundleCheck 从当前编辑器读取已有包与实际成员，单独补入上述 Relic 分组。使用 BuildPipeline.BuildAssetBundles 的显式输入重载、当前 Android 平台和 ChunkBasedCompression，输出限于 client/Library/GameCLI/RelicSystem 下独立目录。沿用 BundleDependencyCheck.WriteReport 检查 Manifest。未调用产品全量配置、修改现有标签、复制 StreamingAssets 或构建 Player。

由主会话独占调度。Arm 在指定隔离 Play 会话登记一次请求，退出 Play 且编辑器空闲后执行。登记超过 10 分钟或写入 cancel.request 可取消尚未开始的任务。跨域重载时需编辑器可载入同一脚本以恢复 SessionState 登记。完成后用 check.py --build 加登记目录复核实际包文件大小、闭包、遗漏和环，再由主会话管理临时产物。
### 构建记录

本次独立目录为 client/Library/GameCLI/RelicSystem/bundle-check-86dda82d05a44e44940a5aa902ec2072。初次退出 Play 时已写 started.txt，延迟回调没有产出输入文件。主会话临时编辑器脚本通过空闲更新恢复本次登记，入口差异记录见 build-entry.patch，脚本 SHA256 为 E0FC4665A604D634E2B6A69D50D2302A81F5AFD928A039511DA3C1C4723D975C。该差异仅保留追溯，不应重复应用。

inputs.json 记录 109 组、8564 个显式成员，藏品 152 个。九个预制体的 AssetDatabase.GetDependencies 递归清单中，未独立指定包的项目共 29 个脚本、5 个 Spine 材质和 6 个 Spine 着色器。这些隐式依赖与缺失 GUID 分开统计。图鉴引用公共字体、通用 UI 和引导，探索另含公共粒子。府邸自身未直接纳入藏品预制体。

当前 Android 构建耗时 154.184 秒，109 包共 325695044 字节。result.json 和 bundle-dependencies.csv 保存框架报告，audit.json 与 verified-build.csv 独立复核成员唯一性、逐包文件长度、SHA256 记录和所有依赖闭包。109 包的闭包字节数与间接依赖集合均吻合，未发现循环、缺失、多余包或公共包反向依赖业务包。miniwow_ui_relic 为 12483918 字节，依赖闭包为 45214337 字节，四个直接依赖与静态分析相同，无间接依赖。结论限于本次显式分组的 Android 资源包，未覆盖整包发布与真机加载。

## 补充播放与关闭观察

135312 的 cache-7 捕获影片已绑定且正在播放。135349 的 cache-4 有两个活跃特效与两台粒子相机。关闭后 cache-9 的影片、引用、加载、特效、相机及渲染目标均清空。复查命令为 python -B tools/relic-system/closeout/replay_more.py。此项未测量原生显存。
