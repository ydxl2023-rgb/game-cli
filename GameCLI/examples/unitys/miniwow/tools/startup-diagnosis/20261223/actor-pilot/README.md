# 单英雄按需加载试点

2026-12-23。用户授权先以一个招募英雄验证机制与收益。本轮只拆英雄 139 的大厅 Spine 表现，配置解析仍保持此前已还原的串行版本。

## 结果

机制验证通过；尚未证明当前个人存档进入大厅有明显加速。
个人存档已拥有 139，所以进入大厅仍必须加载它。未拥有 139 的隔离新档才会省掉这份表现。
Home 原生依赖从 1193 到 1187，移除 hero_20039 的 Skeleton.asset、Atlas.asset、贴图、材质、atlas 文本和 skel bytes 共六项。大厅没有直接引用新 prefab。
逻辑角色 62 个绑定及原有路线仍保留；未隐藏或删除用户已拥有的角色来伪造收益。

## 实现

- `ActorShape` 支持可选 visualPrefabPath。业务要求展示时调用现有 XRes.LoadAsync<GameObject>，加载后绑定已有实体，不重建业务状态。
- `HomeRecruitScene` 通过 SetVisible 投影已有规则。`HomeRecruitRuntime.PrepareViews` 与 Tick 共享同一可用性条件，只准备表现，不提前执行入场路线或派发到达事件。
- `HomeRuntime` 在进入 Ready 前等待实际需要出现的角色准备完成；加载失败返回登录；加载过程中退出沿既有 Unload 处理。
- 本地协程负责交付取消，关闭后 XRes 的全局加载即使迟到也不会创建旧实例。没有增加重复请求代次或玩家阶段机。隐藏或解绑时销毁本持有者的实例，不销毁共享 SkeletonDataAsset。
- XRes.Initialize 在本产品未安装 IAssetsCacher；底层加载引用由既有 Bundle 管理器成对处理。这里没有取得 UIResourceManager 引用，也没有伪造对应 Release。原生资源仍按 Unity/XRes 的既有存活与回收策略处理，不声称隐藏后贴图内存立即清零。
- `DeferredActorVisualSetup.Apply` 通过原生 PrefabUtility/SerializedObject/EditorSceneManager 抽取并保存资产，先 dry-run 后 apply；保留场景、脚本及既有资源 GUID，维持原变换、骨骼、材质和动画参数。`MiniwowRecruitSetup.ConfigureShape` 同步支持独立表现，增量重制时不会把已拆资源重新绑定进场景。

新资产：`Assets/Data/Scenes/Home/Actors/RecruitHero139.prefab`。原 RecruitHero139 根节点、ActorShape、导航和角色绑定继续在 Home 场景。
Unity 原生保存为其他 ActorShape 补充了空 visualPrefabPath 序列化字段，这些角色继续使用原有直接绑定。

## 依据

已读共享开发规范、Miniwow Skill、资源所有权/预加载/依赖约定、development 源码学习、系统及框架章节、Bundle 与 Avatar Skill。
参考 development 的 Fight/Actors/ActorShape 基类、GamePlugin 的 GameUILoader、目标 XRes.LoadAsync/DoLoadAsync 与 XBundleManager.DoLoadAssetAsync。
沿用框架资源入口、状态机与实体/表现分离机制；必要产品差异是让一个大厅角色的表现可迟到而实体已存在。
development 漂移检查仍为 stale，211 项变化，未刷新共享基线。

## 实测

使用当前个人 SQLite 库的只读在线备份建立六份隔离副本。副本仅把现有测试契约所需 profile.initialized 设为 2；其余输入相同。所有测试都验证 MiniwowStore.isolated，未对个人库执行写操作。
另建一个全新隔离存档，验证未拥有该英雄的情况。
原库与保护副本的 SQLite 逻辑摘要在任务结束时一致，见 personal-store-after.json。

### 大厅进入测量

记录正常 UI 请求 ReqLoginEnterGame 至 HomeSystem.IsReady，包含真实配置、系统、场景和页面流程。此边界不是关闭弹窗/开场后的玩家可操作时刻；当时 inputAvailable 为 false，不将结果冒充完整交互就绪。
测试时统一临时启用进程内 Application.runInBackground，结束后恢复 false。MINIWOW_SAVE_DIR 恢复为原值 null，停留 App 场景，Home 已卸载。

|轮次|改造前 ms|改造后 ms|
|---|---:|---:|
|1|5073.88|685.04|
|2|1153.82|1108.36|
|3|1113.51|1110.76|

第 1 组缓存、JIT 与原生资产预读条件不同，不能据此宣称大幅加速。后两轮约 1.1 s，没有足够证据认定几十毫秒差异为稳定收益。
已拥有档 Ready 时 Spine 实例均为 66；未拥有新档 Ready 及稳定后均为 65。新档 1032.53 ms 与已拥有档业务状态不同，不作为配对加速数据。
不得用这个单英雄试点的数据推算全部 56 个英雄的收益。

### 生命周期

9 项实际 Play Mode 检查通过：未加载时绑定原实体、加载中隐藏后无迟到实例、首次显示骨骼初始化、等待期间渲染所有权保留、最新实体位置投影、隐藏后销毁、实体身份保留、重开恢复渲染、Home 卸载清除加载中的对象。
随后经 ReturnToLogin 返回登录并重新进入大厅成功。17.63 ms 的首次克隆显示读数来自已加载过该资源的运行，只是暖缓存观察，不当作冷加载成本。
检查用独立 ActorShape 克隆投影同一个逻辑实体，不改个人或隔离副本的英雄归属；正常已拥有进入与未拥有进入另外通过真实 Home 流程覆盖。
没有额外模拟完整哨子消费/招募交易，也没有逐像素截图比较；演出资源和变换通过原生复制保留。

最初一轮被 Editor 后台运行限制阻断，记为失败而非测量；资产 dry-run 的 Vector3 JSON 自引用错误修正后重试。两次失败记录保留，不计入成功样本。

## 资源包与静态检查

Unity 对当前 activeBuildTarget 构建 pilot 的真实传递闭包，未修改 PlayerSettings 或发布游戏。
实际生成 `miniwow_home_actor_139` 与已有 `miniwow_scene_town` 两包，无循环；bundle-dependencies.csv 和原始 manifest 来自实际构建。
pilot 约 4.4 KB，但闭包约 7.85 MB，因为依赖现有共享 Town 包；不能把 prefab 自身大小当作完整加载成本。并未为一个英雄批量重分现有共享骨骼包。
另外检查全项目 54 个标签的 AssetDatabase 依赖图，无循环，没有任何包反向引用 pilot。
未执行设备端 AssetBundle 运行或 Android 真机验收。

全项目代码检查 passed，0 error、303 个 review；架构检查仍为既有 11 项（10 项条件编译边界和 MiniwowStore 引用 TaskSystem），未改动这些问题。报告保留规则哈希、排除项和静态覆盖限制。
Unity 编译与 Console 检查通过。代码检查器使用 DOTNET_ROLL_FORWARD=Major 运行既有 net8 工具，没有安装运行库。

## 产物与清理

原始 Play 记录 events.jsonl、依赖变化、检查报告、环境审计、实际包 manifest 和二进制摘要保留供复查。
一次性测试驱动已从 Assets/Editor 移除，执行源码归档为 DeferredActorPilotProbe.cs.txt；正式资产制作工具 DeferredActorVisualSetup 保留。
没有创建独立 Unity 工程。临时资源包构建的确切目录为 `D:/sv_client/game-cli/GameCLI/examples/unitys/miniwow/client/Library/DeferredActorPilot/bundles`，在保留 manifest、报告与摘要并核验进程/锁后清理二进制。
隔离存档及只读保护副本路径见 protection.json，位于当前项目 Library/DeferredActorPilot；因含个人存档派生数据及仍需复查，暂保留，不纳入版本控制。其他批次 native23 内容未操作。

收尾确认：一次性驱动移除后 Unity 编译完成，Console error 0，git diff --check 通过，GamePlugin 无差异。
清理只删除三份已逐项核对哈希、Git 跟踪状态及独占文件锁的构建二进制，回收 7.49 MiB；原始清理明细见 cleanup.json。manifest 和报告副本保留，未递归删除目录。
结束剩余空间 C: 133.17 GiB、D: 119.17 GiB。没有把外部磁盘变化计入本次回收。
