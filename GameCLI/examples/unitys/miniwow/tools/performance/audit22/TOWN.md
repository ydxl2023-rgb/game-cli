# 主城运行、线程和长期稳定性

2026-12-22。第 113 章，Windows x64 Mono 非 Development 包，App 与 Home 两个产品场景，完整 Windows 资源。在正式工作区以外换入同一份业务源码和独立采样入口编出的 Assembly-CSharp，未挂 Profiler。保持 Ultra、2x MSAA、vSync 1，启动时 targetFrameRate=60，1080×1920，D3D11 / RTX 3050。仅为记录失焦运行将 runInBackground 设为 true。它是能正常持续产生 Draw Calls 的窗口，不能代表手机或最小化窗口。无帧间隔平滑，无过滤异常值。

## 31 次交替

[分段原表](core/data/soak113/actions.csv) 第 13 步完成登录、签到和首充遮挡检查后开始，#1248–112846，统计相邻两次长测边界之间的完整 LateUpdate 间隔。每分钟约 28 s 静止、6 s 左右交替移动、26 s 停止继续模拟。移动调用产品 HomeRuntime.SetPlayerInput，接受 11,173，拒绝 0。只表示输入受理，不保证遇到边界时位置仍变化。计数清点用 FindObjectsOfTypeAll 和反射，低频分配包含在观测中。没有强制 GC、清空资源缓存或调用 UnloadUnusedAssets。覆盖 1,860.474 s，111,599 帧，平均 59.984 FPS。P50 / P95 / P99 / 最大 16.691 / 19.393 / 20.726 / 439.560 ms。超过 50、100、500、1000 ms 分别 2、2、0、0。原始帧、进程和逐线程文件位于 C:/MWPerf22/soak113。

|指标|进入窗口或第 1 分钟|第 31 分钟|去掉前 5 分钟后斜率 / min|
|---|---:|---:|---:|
|工作集分钟中位 MiB|700.438|698.852|−0.00166|
|Private Bytes 分钟中位 MiB|1177.500|1178.512|+0.00990|
|托管已用末帧 MiB|99.352|102.758|+0.01940|
|托管堆保留 MiB|349.363|349.363|0|
|Unity 分配器已用 MiB|159.061|159.444|+0.00435|
|Unity 分配器保留 MiB|240.582|240.582|0|
|Unity 对象|15,750 → 15,745|15,745|0|
|GameObject / Component|3,199 / 8,581|同左|0|
|Texture2D / Material / Mesh|587 / 187 / 509|同左|0|
|Shader / AudioClip / Animator / Sprite|33 / 22 / 37 / 405|同左|0|
|AssetBundle|23 → 18|18|0|
|活跃事件 / UI 缓存条目 / 缓存引用和|340 / 22 / 28|同左|0|
|主库 B|2,732,032|2,732,032|0|

[分钟趋势](core/data/soak113/minutes.csv) · [最小二乘斜率](core/data/soak113/slopes.csv) · [分类普查](core/data/soak113/objects.csv) · [逐线程](core/data/soak113/threads.csv) · [长帧原表](core/data/soak113/slow.csv) · [独立复算](framework/review.md)

工作集是进程当前物理驻留页，含共享页。Private Bytes 是私有提交量，允许超过工作集。两者不可相加。OS 采样间距约 1.06 s，以最后采样点近似对齐最后一个游戏帧。分钟边界有秒级误差。OS 工作集也不能替代 GPU 本地驻留量。另从第 6 分钟起用 Windows GPU Performance Counters 按进程记录专用、共享、提交及 3D 引擎利用率，原表 C:/MWPerf22/soak113/gpu.csv。该指标与 Unity 的 Graphics 和 Texture 口径不同。

**判断。** 后 26 分钟托管谷值约 97.25–97.32 MiB，独立复算谷值和中位斜率均略低于零。按末帧拟合的正斜率受采样落在收集周期的位置影响。保留堆持平，不能将保留空间判为泄漏。最初五个包在约一分钟后释放，18 个包持续驻留，符合包图风险线索，尚需分离依赖环与活跃场景的必要引用。返回登录的最后一次清点发现 8,358 个对象、3,365 个组件、7 个活动订阅，UI 缓存 22 项、引用 29，纹理与材质仍为 587 / 187，未把这些对象全归为失效对象。游戏正常退出后数据库 integrity=ok，隔离标志正确。该输入的离线收益已满，idle.elapsedMs 和 pending 未变，throughMs 与旧档差含离线时间，不能据此推算 31 分钟的实际产量。主城业务、医院与旅店推进继续运行。独立领取后生产另测。

本窗口未观察到持续的对象数或托管活集增长。Private Bytes 的小幅正斜率需用更长同条件运行与多次返回登录确认。不能以这一份 31 分钟样本证明所有流程无泄漏，尤其不能覆盖页面缓存的计数失衡。

## CPU 时间、等待和异常

- 主线程墙钟 Main Thread 平均 16.669 ms，PlayerLoop 16.665 ms，WaitForTargetFPS 均 13.474 ms。三者有包含关系，也混有调度等待。用 ProcessThread CPU 时间差核对，主窗口线程 73576 消耗 354.531 CPU 秒，折算 3.177 ms/帧。UnityGfxDeviceWorker 63936 为 46.984 秒，0.421 ms/帧。Job.Worker 合计 185.563 秒，1.663 ms/帧。其余线程约 44.8 秒。进程平均消耗 0.340 个逻辑核。并行线程不能相加后当成帧墙钟。未命名线程不强行判为渲染线程。Recorder 的 Render Thread 不可用。
- GC.CollectionCount(0) 增量 1,788，GC.Collect marker 均值约 0.0535 ms/帧。计数不等于完整阻塞次数，marker 不一定包括所有增量切片。普通构建 GC Alloc 计数不可用。在同档开发版和单独插桩构建测量字节，不向该长测逐帧外推。
- #55307 和 #58916 分别 105.524、439.560 ms。两帧都在主城静止期，均未跨 GC 计次，次帧读出的主线程 marker 为 91.417、426.785 ms，等待限帧仅 0.080、0.061 ms。距上一次对象清点已 46、59 帧。未采到同步调用栈和线程等待事件，不能归咎于清点、SQLite、显卡或某个业务方法。后续用同输入做异常触发的文件 I/O、线程调度与业务分段环形记录。
- 实际聚焦 78,472 帧约 59.978 FPS，失焦 33,127 帧约 59.999 FPS。Windows 进程前台占比与 Unity 记录核对，未把这一结论推广到 Editor。Windows 的平衡电源方案和 60 Hz 显示环境未调整。未取得 NVIDIA 控制面板的进程级后台限帧值。

## 需要先动的代码

[主城 GC 榜](core/data/t113/idlegc30.csv) 与 [CPU 榜](core/data/t113/idlecpu30.csv) 来自另一轮带签到遮挡、未获得移动资格的 295 个主城区间。主城仍在更新。平均 62.3 次的税务投影与三十余次医院投影是优先级依据。它们并非长测的逐帧字节。

1. HomeInnRuntime.Tick:73–75、HomeHospitalRuntime.IsBusy:213–214 在访问者循环里问英雄是否忙碌。后者每帧 32 次，旅店每帧 29 次。HomeVillageEntity.Dungeon:89 将全部税单 Where + ToArray，再复制结果。18,380 次投影带出 1,470,400 次 IsPending，后者自身 0 B。热点是重复查询规模。BlacksmithEntity.HasPurchase:437 用捕获 heroId 的 Any，17,995 次，自身 3,023,160 B。
2. 旅店触发 8,555 次 CaptureHospitalVisits，另有三条各 295 次的来源。HomeVillageEntity.Hospital:17 共返回 9,440 个投影，包含复制的 20,541,440 B。其中 VillageCopy.cs:5150 的 151,040 次住院项复制占 14,499,840 B。该复制方法还被其他调用者用到，不能把它的全榜总数再相加。旅店自身每帧 11,340 B。只消除内层 29 次住院投影的理论上界即 63,104 B/帧，未扣替代查询成本。
3. HeroEntity.ReadMaxHealth 沿 BlacksmithEntity.CaptureAttributes:546→556 触发 11,670 次完整属性路径，包含分配 19,024,660 B。来源 ReadHealth 9,540 次、HospitalEntity.Request 1,350、CheckService 720。与调用者及技能、装备副本重叠。第二阶段独立比对纯数值路径。BuildingEntity.cs:243 对每次服务读取扫描配置并按 Order 排序，1,350 次，自身每次 1,584 B。
4. 单纯 Activity 查询不能解释全部消耗。UpdateIdle 在该 295 帧窗口内 295 次、0 B。InnEntity.AdvanceProduction 与 HospitalEntity.AdvanceProduction 各 45 次、自身 0 B，候选拷贝在上游。CaptureDispatches 主要在场景构造，在这里未进入日常热点。详见 [NPC、事务及战斗分析](sql/README.md)。

## 角色、路径与表现

以下均按 [idlecpu.csv](core/data/t113/idlecpu.csv) 295 个区间复算。角色、已拥有英雄和显示对象是三个集合。

- 每帧有 62 次 ActorEntity.Update 调度，共 18,290 次。ActorEntity.cs:125–144 对停止、无移动或无输入状态会早退，方法自身分配为零。HomeRecruitRuntime.Tick:27–54 每次枚举配置，ShowActor 16,520 次即每帧 56 次，IsDispatchHidden 每帧 30 次，各调用方合计 FindActor 每帧 106 次。可见性更新仍有全量查询。先验证配置、解锁和派遣状态变更时的失效边界；不要影响到达事件、表现与交互。
- ActorShape.cs:110–145 每帧 36 次 LateUpdate→Refresh，10,620 次刷新，Self 约 32.41 µs、700 B/帧。状态通过 System.Enum 表示，有值类型装箱机会，需逐点复核。已保留 animationView 和相机引用，仍读取 transform、朝向、写位置和动画时间。不能由此推导所有骨骼求解、蒙皮和剔除耗时。HomeHospitalWorldView.LateUpdate、HomeInnWorldView.LateUpdate 各 295 次，Self 约 11.54、10.27 µs/帧，明显低于高频投影。UIHomeBuildingEntries 每帧 6 次刷新居民条目，当前段自身字节为零。未取得逐个 GetComponent 或 Transform 原生调用的独立时间。
- 寻路在 HomeScene.cs:579–606 创建 NavMeshPath 并读 corners。招募路径先检查 entryWalk、available、routes.Add、owned。主城每帧进入 MoveToDestination 不等于每帧重算导航。现有段没有证明大量重复 CalculateRoute。派遣 Tick 295 次自身 0 B，另测真实派遣档。HomeSceneInput.cs:220–228 对交互碰撞体射线检测，HomeSceneCamera.cs:190 用平面射线。产品 Systems 目录未检出声明 void FixedUpdate 的实现，仍有引擎物理和输入成本，不能报告为 0。
- HomeVillageRuntime.cs:101–133 的顺序是时间推进、回收路径、显示村庄、玩家移动与进出区域、探索、交易召回、派遣、墓地、税、购买、住宿、住院。仅 UpdateIdle 返回变化时同步派发 IdleTimeChanged。投影前后可能被同步事件或提交改变。优化后对同帧先购买再判断是否入院、回程、恢复和提交失败做顺序回归。主城静止窗口中数据库文件大小不变不能证明无写入，需用语句或事务 ID 统计。
