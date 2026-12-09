# Miniwow 五个大类整体整理方案

日期：2026-12-09。研究基线：`304e87f3`。本文件是可实施方案，不是重构完成报告。

本次范围同时覆盖 BattlePassageView、BattleLaneView、HomeScene、HomeSystem（含 Settlement partial）、HomeVillageEntity（含 Inn、Dungeon、ExploreGrowth partial）。它们作为**一个整体交付范围**，内部按依赖安排实施顺序，完成条件对五类一起生效，不把其中若干类留作另一批。

本轮只新增本方案；不修改生产 C#、Unity 资产、配置或存档，不启动 Unity / Play Mode，不提交 Git。初始工作区干净。未重新处理前轮已完成的五项审查，也不把固定“万”文案问题扩入本轮。没有消费者的 createdFrame 不补建。

## 1. 采用的方案及规模

目标是把不同生命周期的表现、输入和业务规则归还真实所有者，同时保留目前正确的统一编排与村庄提交。不能把文件变短作为设计正确的证明。

|目标|本批实际变化|完成后的保留职责|
|---|---|---|
|BattlePassageView|将集结、战场 HUD、结果内容分别交给三个具体表现组件；公共阶段切换和转场继续由 Passage 协调|集结→战斗→结果→回城的页面阶段衔接，虹膜和加载遮罩；不结算、不改报告身份|
|BattleLaneView|技能粒子、投射物、连击图标和实例清理交给一个 BattleLaneEffects；清掉逐帧销毁演员 LINQ 清扫|一条路的报告游标、演员及血条投影、Spine 动作完成、房间 DOTween、倍速与结束通知|
|HomeScene|输入移入 HomeSceneInput；跟随/设施/集结相机并入现有 HomeSceneCamera；恢复出生点的业务选择移入村庄查询|场景绑定、ActorShape、导航注册/适配、世界挂点和投影、场景组合清理|
|HomeSystem|真实拥有 residentGuide 的导航握手移入 HomeResidentGuide；去掉若干无用整档读取和同次刷新重复快照|唯一 Home System：场景、主 UI、开场 UI、村庄页面、设施遮挡和会话生命周期的统一编排|
|HomeVillageEntity|购物候选计算归已有 ShopEntity；招募结果确认归已有 RecruitEntity；增加只读恢复位置查询，替代场景解析存档|唯一村庄存档、Snapshot/Commit、跨领域原子交易、收据、战斗复合结算、派生 Entity 更新；现有事务 partial 只作源码组织|

新增六个具体类：BattleGatheringView、BattleFightHud、BattleOutcomeView、BattleLaneEffects、HomeSceneInput（MonoBehaviour），以及普通 C# 对象 HomeResidentGuide。复用现有 HomeSceneCamera、ShopEntity、RecruitEntity。

精简后的设计只提取有明确职责的组件，角色恢复使用普通领域查询，迁移使用本次固定字段映射。分配优化限定为已定位的 Lane 逐帧 LINQ、Home 同次刷新重复快照和会话资格查询的整档复制；其余路径保持现有机制，不增加缓存或统一恢复流程。

整体复杂度为**中等**，资产迁移与回归成本高于纯 C# 拆方法。涉及四个现有持有组件的资产、多套制作/修复脚本和反射探针，不能称为“小改动”。不承诺任意目标行数，也不声称未测量的零 GC。

## 2. 阅读、证据和适用边界

已读取根目录、Miniwow、client 的 AGENTS，`skills/oathx/development-rules/SKILL.md`，Miniwow 项目 Skill、runtime-conventions、group-battle，development 的 README / SYSTEMS / FRAMEWORK / AUTHOR-STYLE，Oathx 索引及 Battle、Actor、Widget、Entity 的相关约定。

执行 `python skills/oathx/references/development/index_sources.py`，返回 `stale`（559 个已索引文件；含 XEntity、XEventDispatcher、XPluginManager 等变化）。**没有刷新基线**；本轮结论来自以下实际方法，不以旧研究哈希证明 API 当前有效。原作风格来源记录中的 `G:/Oathxs/...` 路径不是本机可直接采用的目标工程路径；本方案沿用其已确认的直接业务方法原则，并检查本机 development 与目标 LocalPackages 的实际机制。

### 2.1 本轮实际检查的方法

|源码|检查到的实际机制|本产品差异/方案约束|
|---|---|---|
|development `Assets/Scripts/Systems/RuntimeSystem.cs`，LoadSystem / DoLoadAsync / UnloadSystem|dispatcher 装卸后等待帧末再通知|帧末不是 Home 场景就绪；保留 Miniwow HomeRuntime 的实际 Ready 和 HomeReady|
|development `HomeSystem.OnDetive/Refresh`、Fight/Actors/ActorShape|Home 统一页面开关；Widget 投影实体；ActorShape 的状态机基类分工|不复制参考工程旧的重复 OnActive 检查、匿名 Subscribe、具体系统引用；ActorShape 参考是空壳，不据此新增玩法状态机|
|目标 `LocalPackages/com.oathx.widget/Runtime/UIWidget.cs:118` Ref、Bind、Unref、Active；Send/Post|Ref 建 Metadata/VM 关系后调用 Bind，失败清理；Send/Post 经当前 UISender；Active 不等于重绑|新增表现子组件不各建一套窗口加载或 VM 缓存；业务换阵请求由 UIFight 的 Send 发出|
|目标 `com.oathx.widget.extension/Runtime/Scripts/UISystem.cs` OpenWidget<T>(Action<T>, Transform)、两个 LoadAsyncWidget 重载、CloseWidget(Type[], Action, bool) / CloseWidget(Type, Action, bool)|加载身份保存在 loadingMap；关闭先移除加载身份；迟到加载不再创建旧页；Type[] 逐项关闭|保留 HomeSystem 的初始化 Coroutine 与局部 widgets 数组；不再加 generation / requestedActive；新增普通协作对象不自行加载窗口|
|目标 `com.oathx.core/Runtime/XActionStateMachine.cs`、`XEntityManager.QueryEntity/Update`；Miniwow HomeEntity.InitializeActors / ClearActors|框架管理状态/实体推进；同类型管理器槽位与宿主角色集合不同|不把多个角色或普通导航协作对象注册成独立 System；Actor 逻辑时钟仍由 HomeEntity 推进|
|Miniwow 原作反编译 `HotUpdate/Dungeon/GroupBattleController.cs` ToNextAction / ToNextRound / ToNextFight / CreateHero|动作完成推进；交战结束后庆祝/飞币/退出；0.4 秒路结果与最终离场完成是两个时点；角色按参战记录创建|继续消费本地冻结报告，不照搬原 MessageManager/Proxy；Lane 不以粒子完成当伤害或动作完成|
|原作 `Zombie/DungeonProxy.cs` EnterGroupBattle / RecordProgress / FinishGroupBattles|入场、进度与最终结果分离|本产品最终结果由本地报告提供；HomeVillageEntity.SettleFight 只在 Runtime 真完成后提交|
|原作 `Battle/NormalBullet.cs` OnAwake / Fire / OnDestroy，`BattleCharacterEntity.FireBullets`|投射物起终点、方向、FireTime、移动 easing、释放归表现|保留当前多人 source 路径与旧报告路径的差异，不重新决定目标或伤害；提取只移动这些表现资源|

不是原作所有业务逐行审计，也不是所有 tools 的实现审查。五个目标文件及其 partial 已实际阅读；调用链检查聚焦 HomeRuntime/HomeEntity、FightRuntime/UIFight/BattleSystem、已有 Shop/Recruit/Hero Entity 及关键制作入口。工具类型引用清单是迁移覆盖证据，不冒充逐方法工具验收。

原始静态证据位于忽略目录 `../../.ai-debug/five-class-plan-20261209/`：`target-hashes.json`（九个源码文件 SHA256/行数）、`asset-owners.json`（脚本 GUID→资产）、`tool-type-references.json`（已跟踪工具代码的类型引用）、`authoring-property-evidence.json`（19 个制作脚本的绑定摘录）。这些证据是本机研究辅助，不替代实施后的 CLI 原始输出。

### 2.2 当前规模与真实调用边界

|文件（以下源码位置以 client/Assets/Scripts 为根）|行数|关键证据|
|---|---:|---|
|Systems/Battle/BattlePassageView.cs|1618|Assemble:665、TickGather:803、ChangeDeployment:959、UpdateRoom:1060、ShowOutcome:1090、OnDestroy:1186、BindPartyCards:1305、DepartThroughPortal:1505|
|Systems/Battle/BattleLaneView.cs|1341|Open:457、Tick:507、SetPlaybackSpeed:599、Close:620、AdvanceAction:655、CompleteEncounter:760、StartWave:1192、BeginEntrance:1261、OnDestroy:1330|
|Systems/Home/Scene/HomeScene.cs|1184|FocusGathering:292、Initialize:345、CreateActorDefinitions:401、ShowVillage:582、BeginPointer:698、SetInputEnabled:938、Update:983、LateUpdate:1027、OnDestroy:1061|
|Systems/Home/HomeSystem.cs + .Settlement.cs|933 + 174|OnActive:45、UninstallHome:224、OnOpeningOpened:303、RefreshVillage:505、OnTaskPresentation:657、OnResidentNavigationFinished:739、OnFacilityPresentationChanged:822；Settlement 的页面开关及 UpgradeBuilding|
|Systems/Home/HomeVillageEntity.cs + .Inn / .Dungeon / .ExploreGrowth|1124 + 151 + 185 + 50|构造:244、Snapshot:297、Purchase:577、SettleFight:605、RecordAssembly:692、CompleteEquipmentPurchase:918、Grant:1008、Commit:1107；Inn.AdvanceInn；Dungeon 的付费集结/税金提交|

实际所有权链：HomeSystem→RuntimeManager→HomeRuntime→HomeScene；HomeEntity→HomeVillageEntity→BuildingEntity/HeroCollectionEntity。BattleSystem→FightRuntime→UIFight / 三个 Lane；UIFight 的 surface 与 BattleNumberPresenter 属于页面，Lane 借用 presenter 创建血条并主动 ReleaseHealth。Runtime 卸载先 Close lane、停止 Boss 血条，再关闭 UIFight，最后异步卸载战场 Scene；RenderTexture 由 Lane.OnDestroy 释放。

## 3. 最终目录和依赖

```text
Assets/Scripts/Systems/Battle/
  BattlePassageView.cs       # 现有脚本 GUID 保留：页面阶段、转场
  BattleGatheringView.cs     # 集结 UI 动效、真实世界行走和出发
  BattleFightHud.cs          # 战场三路叠层、Boss 与成员 HUD
  BattleOutcomeView.cs       # 已接受结果、奖励卡、统计、任务丝带
  BattleLaneView.cs          # 报告播放与房间/演员/血条
  BattleLaneEffects.cs       # 当前路的技能特效与投射物资源
  FightRuntime.cs            # 仍是战斗 Runtime owner
  UI/UIFight.cs              # 既有 Widget；发 UI 业务请求、页面/视口集成
  VM/VMFight.cs              # 不因拆组件重排已有 Binding

Assets/Scripts/Systems/Home/
  HomeSystem.cs              # 统一 Home 生命周期、具名订阅、UI/Runtime 编排
  HomeSystem.Settlement.cs   # 保留实际 Home 页面编排，不将 partial 当成解耦成果
  HomeResidentGuide.cs       # 当前任务导航握手；不注册 System/XEventModule
  HomeVillageEntity*.cs      # 一个 aggregate，一份 state，一处 Commit
  HomeEntity.cs              # 配置、逻辑角色集合、唯一角色 Update
  Scene/HomeScene.cs         # 既有目录例外：场景组合/导航/挂点/投影
  Scene/HomeSceneInput.cs    # 同场景专用输入组件
  Common/HomeSceneCamera.cs  # 复用既有 Home 专用组件目录与脚本 GUID

Assets/Scripts/Systems/Shop/ShopEntity.cs
Assets/Scripts/Systems/Recruit/RecruitEntity.cs / RecruitEntity.Rewards.cs
```

不新建 Components/Data/Services 等目录；Battle 的普通 MonoBehaviour 放系统根，UI/VM 继续专门目录；Home/Scene 与 Home/Common 使用已确认例外。

依赖是 Passage→三个表现组件，Lane→Effects，HomeScene→Input/Camera，HomeSystem→ResidentGuide。子组件不反向拿整个 Passage/Lane/HomeSystem 作 owner，不公开私有 UI 引用/字典，不让业务 System 相互引用。HomeRuntime 是宿主执行器，输入/导航继续调用其已有明确操作方法；这是世界输入适配，不是引入一个具体业务 System。

## 4. BattlePassageView：按阶段所有权整理

### 4.1 现状与边界

同一类同时持有集结面板、世界 marchers/NavMeshPath、法师/传送门、全屏 iris、三路 Boss HUD、成员详情、最终奖励和回城加载。`BindPartyCards` 同时写 gathering、routeMembers 与 settlement 引用；`Assemble` 注册所有阶段按钮，构造世界人物和材质；这才是耦合，不是 1618 行本身。

`deployedReport` 是同一场报告展示引用；`FightRuntime.report` 才是本场 owner，`BattleDeploymentEntity` 拥有换阵预算与冻结身份。不能让三个视图各保存/修改一份“当前战报”。允许各视图借用同一个只读报告；变化由父级显式 `BindParty(next)`，不得用 Update 查 Entity 重建阵容。

### 4.2 字段、方法与 API 落点

|完成后的类|迁入的具体字段/方法组|必要 API 与状态所有者|
|---|---|---|
|BattleGatheringView|gather/panel/depart/back/status；gathering*/party* 中集结节点、heroOperation/operated*、selectedProfessions；gatheringRoster/Lanes/Slots、arrived、marchers、nativeHealth、gatheringPaths/Corners、departureRunning、mage/portalEffect/portalLeadIn、nativeGathering；BuildGatheringRoster、GatheringDestination、ShowHeroOperation、SelectProfession、ShowPortal、Set/AdvanceGatheringRoute、TransferOrigin、集结卡投影、头部 easing、Depart/DepartThroughPortal|`Assemble(report, models, scene, cancel, ready)`（模型按冻结 roster 顺序，由 UIFight 现有 FindModel 解析）；`ChangeDeployment(next, remaining)`；`TickGather(delta)`；`CanEditDeployment()` / `LimitToAssembly()`。拥有实际集结资源/出发 Coroutine，不拥有奖励或战场 HUD|
|BattleFightHud|lanes、warnings/warningText、bossNames/Announcement/CanvasScale、bossBars/Fills/Meters/Titles、laneEnds/seals/outcomeClips、bossRevealClip、win/loss Seal 尺寸/偏移、defeat、routeDetails/Members/Headings、detailToggle、routeMemberCounts、bossTime/StartUi、laneOutcome*、detailTime/Manual；BeginEncounter/UpdateBossHealth/EndRoute/UpdateRoom/FitBattleLane/FitBattleControls/StopBossHealth/ToggleDetails/SetHeroDetails|`BindParty(report)`；`BeginEncounter(index,boss)`、`EndRoute(index,won)`、`UpdateBossHealth(...)`；`TickLane(index,lane,elapsed)`。持有 UI 通知时钟和 Boss meter 清理，借用 Lane 的已播放生命值|
|BattleOutcomeView|outcome/resultStage/groupSeal/groupDefeat；result*/settlement* 节点、overviewPortraits/cardSeals；statistics/Text/Buttons/Close；clearTask/quest*、outcomeBackdrop/outcomeTime/questCompleted；rewardCaption/Item/Quantity/Cards/Icons/Quantities/IconKeys/IconSprites；ShowOutcome/TickOutcome、统计卡投影|`BindParty(report)`；`ShowOutcome(settledReport,task)`；`Tick(delta)`；`Hide()`。只展示已提交数据；统计按当次报告计算，不查当前英雄属性|
|BattlePassageView|三个组件的私有序列化引用；iris/irisTemplate/irisMaterial、irisProgress、entryLoadingFade/Hold；loading/Label/Black/Art/loadingTime；OpenScreenFocus/RevealLoadedBattle/ReturnToTown/TickReturn；统一调用 Assemble/EnterBattle/ShowOutcome/关闭|对 UIFight/FightRuntime 保留现有阶段 API，内部改为明确组合。拥有转场 Coroutine/材质，不维护第二套 MatchPhase、ready 或预算|

表中 `gathering*`/`party*` 按用途迁移，不做字符串前缀搬家：例如 settlement 侧头像/等级只归 Outcome；routeMembers 只归 HUD；source 美术表允许各视图序列化引用同一 Sprite 资产，绝不复制纹理。不要为减少少量美术引用数组建立新 ScriptableObject 数据仓库或运行时缓存。

`BindPartyCards` 必须拆成三处各写自己引用的 `BindParty`。共同输入是同一 report，不让 Gather 调 Outcome/HUD，也不让 Outcome 反查 Gather。显示顺序仍按 displayOrder；`instanceId / modelId / ownedHeroId / lane / slot` 各自用途保持，换阵复用原世界对象，不重抽、重付费或替换 attempt。

现有 UI 行为继续区分：职业筛选/详情展开/统计关闭是本地展示；换阵是业务请求。新 Gather 用一次绑定的 `Action<int> swapRequested` 将所选 ownedHeroId 交 UIFight 的具名 `OnSwapRequested`，由 UIFight 内部 `Send(new ReqFightSwap { ... })` 发出，保留现有 Req 类型/字段含义（当前字段仍名 modelId，不趁机改协议）。不由 System 注入按钮委托，不在表现组件直接调用 dispatcher。取消/ready 为现有同 Runtime 生命周期回调，不转换成新总线。

### 4.3 转场与关闭契约

出发 Coroutine 仍逐人 jump→等 1/3 秒→run→真实导航；全部启动后触发 Passage 的 ScreenFocus（保留两次 yield null）、等待 1 秒、关圈、等待既有 entryLoadingHold，才报告 departureFinished。跨组件交接只需一个具名回调 `BeginScreenFocus`，它开始既有 Coroutine；不新建定时器、并行代次或按“全部人已到传送门”另改时点。

Gather 的出发许可与本场 ready 由 Gather 持有；Passage 不再复制 ready/departing。Iris 的 Tick 使用同一次 delta；虹膜开始通知与其原来的帧边界不变。进入战斗仍在房间真正创建后 RevealLoadedBattle，现有一秒线性淡出与记录延迟差异保持，不把它们改成倍速战报时钟。

Parent 的显式 `Close()` 由 UIFight/FightRuntime 退出路径调用：先停止其转场 Coroutine，Gather 停出发 Coroutine/清 callbacks/释放 nativeGathering 与 portal，HUD StopBossHealth，Outcome 解除本实例按钮监听；随后释放 irisMaterial。OnDestroy 只作同一清理方法兜底；不让多个 OnDestroy 分别释放同一资源。资源若因父节点 Destroy 自动销毁，代码只清本方句柄，避免二次拥有。

## 5. BattleLaneView：保留播放整体，只分离特效资源

### 5.1 必须保留在一个 owner 的状态

`Tick` 先维护已退役演员和效果，再检查 finished/entrance/roomSequence，按 playing 和 cursor 推进。`AdvanceAction` 的 nextImpact、nextDamage、activeAttack 与 choreography.Duration/AdditionalTime 共同决定动作完成；不是任意一个计时器到点就 cursor++。

`CompleteEncounter` 拥有房间结束的 DOTween：死亡等待、血条淡出、庆祝、间隔、下一房间或最终退出。最终 outcomeReady 在退出 0.4 秒通知，finished 在实际退出序列末设置。`BeginEntrance` 把平移、视差、Boss 延迟出生、暂停接入同一 Sequence。将它们拆到一个“游标类”和另一个“动画状态类”，反而要共享大量状态并互相回调，所以本批明确不做这种拆分。

保留字段：actions/cursor/wave/formation/playing/choreography/actionTime/nextImpact/nextDamage/castPlayed/sourceProjectilePlayed/activeAttack/roomPause；actors/alliedActors/alliedHealth/alliedBars/bars/maxima/modelRoots/modelKeys/bossInstances；hero/enemies/health、运动/出生/死亡及两个 Sequence；相机/RT/视口和同步通知。`Apply` 仍在 Lane 按记录更新已消费生命、动画和血条，不转入特效类，也不重新计算伤害。

### 5.2 BattleLaneEffects 的实际边界

迁出 `sourceEffectKeys/sourceCastEffects/sourceHitEffects/sourceProjectileEffects`、`effectKeys/castEffects/hitEffects/projectilePrefab/bossFinish/defeatDebris/comboIcon`；`liveEffects`、`projectile/Start/End`、`sourceProjectiles/Starts/Ends`、`comboStatus`；SpawnEffect/SpawnSourceEffect 和投射物插值/清理。Lane 中的 sourceEffectIndex/effectIndex 查表可转为 Effects 的私有索引；“本次走 source 还是旧报告表现”仍由 Lane 按冻结 formation 作一次选择，不能靠素材是否存在擅自降级。

以明确的业务方法交互，例如：

- `effects.PlayCast(choreography, source, from, to, direction, speed)`；实例由 Effects 持有。
- `effects.FireProjectile(choreography, source, start, end, direction, speed)`、`effects.AdvanceProjectiles(actionTime, choreography, source)`；多人逐目标调用，起终点由 Lane 在原 FireTime 同步解析，Effects 不拿演员字典/整个 Lane，不选目标。
- `effects.PlayHit(...)` / `PlayDebris(position)` / `ShowCombo(strikerTransform)` / `EndAction()` / `ClearEncounter()` / `SetPlaybackSpeed(speed)` / `Tick(elapsed)` / `Close()`。这些是具体表现操作，不加接口层或通用消息包装。

最多六个实参是现有播放数据/坐标/方向/倍速，不是一个庞大构造函数。挂点仍由 Lane 的 SourceHitPoint/ShowNumber 读取自己的演员与 frozen model 映射；不公开 UI/Transform 集合来方便 helper。Effects 可暂持连击图标的挂载 Transform，但不读取/修改 ActorEntity 或村庄。

`actionTime` 只在 Lane 累加；Effects 的投射物进度由传入的绝对动作时间算出，没有另一份 elapsed。`castPlayed/sourceProjectilePlayed/nextImpact` 只在 Lane，Effects 不再记“是否已触发”，避免同一次效果双播。liveEffects 仍接收原 elapsed，BattleEffectView 内部 speed 继续控制粒子；不能给它 dt=elapsed*speed 后再乘一次 speed。

Spine `activeAttack.Complete` 仍由 Lane 订阅/解除。倍速事件仍同步先到每条 Lane，再传播给 skeleton、entranceSequence、roomSequence、Effects；HUD/Boss 血条/路结果继续用独立 UI 时钟，不跟随这个 multiplier。

### 5.3 清理与低 GC 修正

当前 `Tick` 每帧 `modelRoots.Keys.Where(actor => !actor).ToArray()` 是明确的分配入口。改为在 StartWave 销毁每个敌人前取出并 Remove 对应 modelRoots 项，再 Destroy root；整路退出按相同所有权清理。逐帧不再创建键快照，不新增待删缓存。必须检查一次 StartWave 中旧 actor/modelKeys/bars/maxima 的更新顺序，避免删掉持久盟友或提前丢掉 Boss 死亡挂点。

Close 保持先 closed、清回调、Kill(false) 两个 Sequence、解除 activeAttack，再释放借用 presenter 创建的血条，并 `effects.Close()` 停止/销毁其当前粒子和投射物；OnDestroy 再处理 camera.targetTexture=null、target.Release/Destroy。RT 只由 Lane 持有，Effects 不释放 RT；UIFight 只清 surface.texture 与自己的 presenter。关闭后不能继续 Tick/发 encounter/outcome/boss 通知。

`bossHealth`、`heroHealth` 等历史观测字段先核实际消费者再删除；不能以名字像镜像就盲删。保留现有 bool 的明确含义：closed 是等待 Scene 真卸载期间的退役所有权，outcomeReady 与 finished 表示两个真实时点，不合并成一个“更简单”的完成标志。

## 6. HomeScene：输入、相机、恢复选择归位

### 6.1 HomeSceneInput

迁出 joystick、clickThreshold、gestureActive/pressed/pressPosition/pointerId、inputEnabled、uiHits；以及 BeginPointer/MovePointer/EndPointer/CancelPointer/IsBlocked、输入 Update、OnApplicationFocus/Pause。输入组件私有序列化绑定 sceneCamera、hospital/building/visitor 的点击 collider 以及业务 ID，Initialize 时接收现有 HomeRuntime 和 playerConfig；不接整个 HomeScene 或具体 System。

API 为 `Bind(HomeRuntime runtime, Config.Actor config)`、`SetInputEnabled(bool)`、`AcceptsInput()`、`Release()`；Begin/Move/End 保持明确可调用方法，制作/验收探针直接定位 Input，不为旧探针保留全套 HomeScene 转发。

保持单指身份、多指取消、threshold 随设计宽缩放、按下时 UI 阻挡、已捕获摇杆跨 UI 可移动、放开时重新阻挡判定、医院点击 PostEvent 与其他旧交互 Runtime 调用顺序。业务资格仍由 Entity/System 校验；输入组件只是命中与意图适配。HomeScene 不再有另一套输入 bool 或每帧轮询。暂停、失焦、禁用、场景 Release 都走同一个 CancelPointer，逻辑输入清零。

IsBlocked 随输入代码迁移，保留现有 PointerEventData 创建和 RaycastAll 调用方式。本批不增加 EventSystem 身份跟踪或输入事件对象缓存。

### 6.2 复用 HomeSceneCamera

现有 HomeSceneCamera 仍是旧手势检查器，HomeScene.SetInputEnabled 无条件把它 disabled；只有 Editor 的 MiniwowHomeProbe 直接调用 Pan。不能简单把它重新 enabled，否则旧 Update 的拖拽/滚轮会与玩家跟随冲突。

将 HomeScene 的 cameraOffset、facilityCameraPosition、previousGatheringZoom/gatheringZoom/gatheringCameraSpeed 及原 LateUpdate 的相机段迁入**同一个** HomeSceneCamera。以 `Bind(player, playerConfig)`、`FocusFacility(Vector3? target)`、`FocusGathering(...)` / `FinishGathering()`、`Tick(delta)`、`Release()` 管理；由 HomeScene.LateUpdate 在原顺序显式 Tick，不增加第二个 Update/LateUpdate 时钟。camera 的启用不再代表接受拖拽，移除旧自动手势 Update，保留 Pan 的显式工具能力及原半径/投影语义（仍被 MiniwowHomeProbe 使用），不扩展产品手势。

HomeScene 保存 gatheringPresentation 作为“当前谁显示村庄角色”的唯一状态，因为它还控制 ActorBinding 隐藏与世界挂点；Camera 不再复制这个 bool，可用当前 `FocusGathering` 输入选择自己的相机目标，Tick 由 HomeScene 传当前集结展示标志。旧 zoom 的保存/恢复属于 Camera，自身保存一次真实数值，不把它镜像到 Runtime/System。

HomeScene 继续持有 gatheringPoints/Entrance/Transfer/Mage/ScreenFocus 的场景绑定。FocusGathering 按原顺序：清购买表现→切角色可见性→更新相机目标→同步 Fire `BattleGatheringSceneAvailable`，其 camera 是借用，points/matrix 是脱离 Transform 的值；不能改成排队事件。FinishGathering 仍由现有 BattleGatheringReady 到达，切回原 ready 视角。

LateUpdate 最终顺序保持：ActorBinding 的 ShowOutsideGathering → Camera.Tick → joystick.Follow（Input 提供明确的投影更新方法）→ npcSelections.Refresh。隐藏/重建 Shape 不重置 ActorEntity，付费就餐中的角色隐藏与集结隐藏继续叠加。

### 6.3 恢复出生点的业务查询

CreateActorDefinitions 保留原来的顺序代码和遍历，只将业务条件与配置位置选择交给 HomeVillageEntity 的几个明确查询。例如：

- `TryGetRecoveryPosition(int actorId, out Vector3 position)`：判断主英雄治疗/探索状态并选择配置位置。
- `TryGetRecruitPosition(int actorId, int heroId, out Vector3 position)`：判断当前招募配置对应角色及已拥有状态，返回该配置落点。
- `TryGetDispatchPosition(int actorId, ExploreDispatchSave dispatch, out Vector3 position)`：判断当前派遣记录是否需要恢复在出口。
- `ShouldRestoreAtInn(int actorId, InnVisitSave visit)`：判断当前用餐记录是否需要恢复在旅店；RestPoint 的引用和位置仍由场景使用。

这些查询直接返回 bool/out，只读状态、当前记录和配置，不保存调用输入、不持久化、不调用导航。场景继续使用现有 CaptureDispatches/CaptureInnVisits 取得的独立记录，并按原循环逐条调用；没有新增阶段枚举、游标、统一恢复方法或上下文对象。

HomeScene 的 `CreateActorDefinitions(HomeEntity home)` 由 HomeRuntime 显式传参。它仍拥有 NavMeshDataInstance、playerNavigation、Sample/Warp、HomeNavigation 的创建与释放，以及每个 ActorSpawn 的场景绑定。使用现有 ActorSpawn，不新造 SpawnPlan/DTO。

**必须逐项保留原覆盖顺序和每步即时验证，而不是先选最终位置才 Sample：**

|顺序|选择由谁判断|场景适配保持|
|---|---|---|
|1 authored|HomeActorBinding.CreateDefinition|复制 route，ActorShape 仍只绑定实体|
|2 player|现有 playerId/config|2 米 Sample，player config.AgentTypeId + AllAreas；设置 updatePosition/Rotation/UpAxis=false，启用、Warp；安装 `new HomeNavigation(playerNavigation)`|
|3 primary recovery/explore|TryGetRecoveryPosition|Healing 及之后选医院；Traveling/Executing/Returning 探索覆盖为出口；3 米、player config filter，失败仍显式失败|
|4 owned recruit|原配置循环内调用 TryGetRecruitPosition|原已拥有英雄落点 EndX/Y/Z 直接覆盖，不擅加 Sample；配置/身份读取语义保持|
|5 dispatch|原记录循环内调用 TryGetDispatchPosition|排除原 Home/Departing；出口 3 米、player config filter，失败仍显式失败|
|6 paid inn|原记录循环内调用 ShouldRestoreAtInn|仅 Dining/Leaving；原 Inn RestPoint，3 米 NavMesh.AllAreas 的原重载；缺绑定或不可达仍失败|

每条记录仍在原位置立即完成“查询→原参数导航校验→替换 route”；保留原枚举顺序、多个匹配时的后写覆盖，以及中间步骤失败立即结束的语义。沿用直白的 if/foreach，不再抽一个根据来源分派的恢复执行器。

初始化中的 CaptureDispatches/CaptureInnVisits 及其 JSON 副本保持原样，本批不为消除一次性副本引入新的枚举接口。HomeScene.Release 先取消 Input、关闭 agent、解绑 Shape/Camera；NavMesh 注册仍只在 OnDestroy Remove。

医院/旅店路线、NPC 挂点、医院与旅店金币弧线、开放场景小组件访问方法继续在 HomeScene。它们是场景投影职责，不再按建筑各造一个仅转发类。

## 7. HomeSystem：单一 Home owner，分离导航握手

### 7.1 保留统一生命周期

OnActive 的 Subscribe、InstallHome/OpenHome/OnHomeOpened/OnOpeningOpened、OnDetive/UninstallHome、IsReady、facilityPages、RefreshOpening/RefreshVillage、全部 Home Widget 的开关和 HomeRuntime 绑定仍归 HomeSystem。

这些共同依赖同一个 Home 场景/会话，拆成 OpeningSystem / SettlementSystem / FacilityPageManager 会增加平行就绪和关闭状态。Settlement partial 保留；将同一类方法挪到另一个 partial 不算职责分离成果。不存在“先暂时保留后续再拆”的前提：这是本批完成后的明确设计判断。

关闭顺序仍为 UnsubscribeAll → 取消 residentGuide / TaskGuideCancelled → HomeSessionClosing → 清 facilityPages/解除 TaskRewardsRegistered → Stop 初始化 Coroutine → 用局部 Type[] 关闭 Home 所属页面 → RuntimeManager.DestroyRuntime<HomeRuntime>。不让新 helper 另订 HomeSessionClosing 或自己关闭 UI。UISystem 的 loadingMap 取消与 Runtime 的不可取消场景卸载所有权不复制。

HomeReady 保持 OnOpeningOpened 中现有 FireEvent 时点；不能在请求 OpenWidget 返回后提前 Ready，也不能为拆 helper 改为 Post。其他业务系统继续独立经事件协作；Home 不 Query/缓存 TaxSystem/InnSystem/ShopSystem/RecruitSystem 等具体类型。

### 7.2 HomeResidentGuide 的输入、状态、清理

它只持有原来的 `TaskPresentationAction residentGuide`，不另存 buildingId/ready/generation、HomeSystem 或 UI。HomeSystem 构造一个普通对象；Runtime 作为每次执行参数，退出后 `Clear(runtime)` 完成 false 并释放当前 action。此对象不继承 RuntimeSystem/XEventModule，不注册成新玩法系统。

迁出 OnTaskPresentation 的 Navigate 分支及 OnTaskPresentationCancelled/OnResidentNavigationFinished/OnResidentSystemReady/OnManualMovementStarted/OnFacilityOpened 对同一 action 的处理，连同实际 OpenTax(guide) 的接受判断和设施打开事件。`ShowMain` 分支仍由 HomeSystem 处理主 UI 请求。外部 HomeResidentNavigationRequested/Cancelled 是外部 owner 的路线，不归 helper 强占；仍直达 HomeRuntime。

API 例子：`TryNavigate(TaskPresentationRequested request, HomeRuntime runtime)`、`OnNavigationFinished(HomeResidentNavigationFinished message)`、`OnSystemReady(HomeResidentSystemReady message)`、`OnFacilityOpened(HomeFacilityOpened message)`、`Cancel(action,runtime)` / `Clear(runtime)`。这些消息类型已经存在，不加包装事件。System 保持唯一订阅者，可以直接 `Subscribe<HomeFacilityOpened>(residentGuide.OnFacilityOpened)`，符合具名 On 回调；需要 Runtime 的消息用 System 的短具名回调取当前 Runtime 后调用方法，不持有万能 owner。

到达前不打开窗口；TaxOpenRequested 必须同步读 accepted；SystemActive.complete 携带原 action；HomeResidentSystemReady 验证 ReferenceEquals 和 Running 后才打开；HomeFacilityOpened 到页面真准备好才 Complete；取消、手动接管、旧页面回调都只影响匹配 action。明确保留这些真实所有权判断，不换为时间戳/代次。

`HasResidentConversation` 当前 `home.village.Snapshot()` 全量复制只为了 FindStep。新增村庄只读 `HasResidentConversation(RecruitEntity recruit, int buildingId, TaskCollectionEntity tasks)`，在实体边界用原 state 调 recruit.FindStep，不暴露 state，也不缓存每个建筑会话状态。

### 7.3 同次刷新简化

RefreshVillage 当前先 entity.Snapshot 读 energy/limit，再 UpdateResources，随后 Refresh 再 Snapshot 一次。增加 HomeEntity 明确的 `RefreshVillageResources()`，在自身内部只更新现有 state.profile 的 gold/gem，保留 energy/limit；System 再调用一次现有 Refresh，让 Widget 得到唯一脱离副本。不是让 System 读 VM、公开 profile 或建 HUD 缓存。

保留 `OnVillageTreatmentProgress` 的轻量投影，不恢复整档快照或取消摇杆。RefreshOpening 的 `Reconcile(tasks)` 和设施覆盖输入策略仍一次沿现有调用执行，不为“合并刷新”新增队列/脏标记或改变 TaskChanged/HomeVillageChanged 的同步先后。

## 8. HomeVillageEntity：聚合事务不拆散，具体规则回到既有 Entity

### 8.1 为什么保留它的大部分职责

`HomeVillageSave` 同时包含 items、buildings、heroGold/heroGoldById、recruit、explore、inn/tax、blacksmith、deadline、passedStages、assemblies、fightReceipts、lastFight、任务 receipts。现实操作跨多个成员：治疗扣药/个人钱/产出收入；随机战斗记录付费集结、个人收益及待交税；任务激活英雄与碎片；铁匠同时校验旅店/治疗/税/派遣占用。

因此大量 `Snapshot→已有领域Entity修改next→Commit` 是必要聚合入口，不是待拆的转发代码。把每个入口分到持有独立 Save 的子仓库、让 System 逐项调用 Save，或让表现处理完成时直接扣钱，都会破坏同一交易边界。本批完成后它仍可能超过千行，不能用另建十个 helper/partial 伪装成更合理。

### 8.2 本批真正迁出的规则与调用方

|现有内容|目标/API|保留的提交边界与调用迁移|
|---|---|---|
|Purchase 中数量、限购、余额、checked 成本产出、shopPurchases/purchases 更新|已有 ShopEntity 增加 `ShopPurchaseResult CheckPurchase(HomeVillageSave current, Config.ShopGoods offer, int quantity)` 与 `void ApplyPurchase(HomeVillageSave next, Config.ShopGoods offer, int quantity)`；具体同步调用顺序见下文|村庄入口改为 `Purchase(ShopEntity shop, offer, quantity)`，失败先返回、成功才一次 Snapshot/Commit；ShopEntity.Confirm 调用时传 this，成功后 Cancel 原选项。MiniwowShopProbe / Chapter 等实际直接调用者同步改签名，不能留旧业务实现兼容包装。Count/GetPurchaseCounts 的公开只读用途保持|
|AcknowledgeRecruitCall(string) 对 pendingCall 一组字段的匹配和清空|已有 RecruitEntity 增加 `bool AcknowledgeCall(HomeVillageSave next,string receiptId)`|村庄仍拒绝不匹配的当前收据后才 Snapshot，调用实体清候选后 Commit；保留原无参入口获取当前 pending receipt 的含义；RecruitSystem/现有结果页调用无业务变化|
|AcknowledgeHeroReward(taskId,itemId) 的首项匹配/RemoveAt|已有 RecruitEntity.Rewards 增加 `bool AcknowledgeReward(HomeVillageSave next,int taskId,int itemId)`|村庄仍拥有一次 Commit；任务首次授予、重复转片、pendingRewards 顺序/JSON 键都不变；不是“确认=再次发奖”|
|HomeScene 对 recovery/recruit/dispatch/inn 的恢复判断|本方案 6.3 的村庄只读查询|只读，不提交；既有 capture API 不泄露 state；只把出生点来源的判定归 Entity|
|HasResidentConversation 的全量 Snapshot|本方案 7.2 的只读 Entity 查询|给现有 RecruitEntity 同一内部 state 做只读 FindStep，结果只返回 bool|

购物的最直接执行顺序是：村庄 `shop.CheckPurchase(state, offer, quantity)` → 非 Success 立即返回原结果 → `next=Snapshot()` → `shop.ApplyPurchase(next, offer, quantity)` → `Commit(next)` → 返回 Success。CheckPurchase 只读传入的已提交 state，不保存引用、不发事件；按原顺序检查 quantity<=0、剩余限购、`checked((long)offer.Price * quantity)`、余额，分别保留 InvalidQuantity/SoldOut/NoGold 结果和原异常语义。因此这三类普通失败仍不创建整档 JSON 副本。Confirm 原来的开放、无选择和每单最大数量检查也保持在原处。

CheckPurchase 是唯一购买资格校验实现；ApplyPurchase 只操作已获准的隔离候选，按原顺序扣成本、`checked((long)offer.Amount * quantity)` 加商品、`checked(purchased + quantity)` 写限购记录及材料累计次数，不再复制一套资格分支。加商品仍保留原 Add 的非负产出检查、异常类型和 checked 库存加法，不用截断/钳制替代失败。二者处于同一同步调用栈，中间没有事件派发、callback、yield 或 await，候选来自刚刚验证的 state；不增加校验收据、计划 DTO 或事务对象。应用时可以重新计算相同 purchased/cost，这只是少量整数运算，不能提前改变原 checked 的失败时点：成本溢出仍在 Snapshot 前，产出/累计溢出仍只污染未提交候选。共享读数使用 ShopEntity 内一个 `internal static long Purchased(HomeVillageSave saved, Config.ShopGoods offer)`，保留旧材料 purchases 的兼容读取；村庄现有公开 Purchased(offer) 也调用它，避免两处手写迁移规则。成功只有一次 Snapshot 和一次 Commit。

Shop 是业务 Entity，不是静态工具。不得让 ApplyPurchase 再回调村庄、再 Snapshot 或 Save；next 是当前调用栈的同一个候选。招募 static 方法如果沿用现有 RecruitEntity.Rewards 的机制，也必须位于该领域 Entity、只操作传入候选，不另造工具类。具体选择实例/静态沿当前调用方复用，不为形式加载新实体。

主英雄的钱包和多英雄初始钱包补齐继续归 Commit，因为每种首次授予/任务奖励都必须满足该聚合不变量。Grant 的整批奖励、激活、questValue 与 task receipt 继续归聚合，调用既有 RecruitEntity.ActivateReward；UpgradeSettlement 与跨领域条件继续由聚合协调 BuildingEntity；不为这些已直接的业务方法另造“结算服务”。

### 8.3 Snapshot/Commit 和高频特例

普通离散交易保持：在现有便宜前置检查后取一次 Snapshot，在 next 上完成全部校验/计算；成功只进一次 Commit。Snapshot 保留现有 Newtonsoft JSON 深复制机制，本批不改为不完整手写 Clone；尤其 lastFight/FightAction 只读字段构造参数和 JsonProperty 属于兼容契约。

Commit 顺序保持：补 heroGoldById/首次个人钱包 → 序列化候选并 PlayerPrefs.SetString → PlayerPrefs.Save → state=next → buildings.Restore → heroes.Restore。通知在方法成功返回之后由原 System 发送，不在 Commit 中隐式广播。这里的“原子”指当前一份本地聚合档案的成本/产出/收据同一次保存，不冒称 PlayerPrefs 是数据库跨进程 ACID 事务。

**AdvanceInn 是已确认的不同路径**：直接调用 `inn.Advance(state,this,...)`，有真实变化才 Commit(state)，不提前 JSON 深复制。inn.Advance 内部在线工作/跨日时钟的现有更新不能恢复成高频全量复制。该方法产生的 productId 仍在保存成功后回给调用方。异常回滚语义不因本次移动规则扩大承诺。

AdvanceDispatches / AdvanceExploreHorn 仍先 Needs... 判断真实到期，再 Snapshot/Apply/Commit；不要把已建立的廉价无变化路径改成固定周期 Save。其他 CaptureInnVisits/Taxes/RandomEvents 返回独立可变记录的公开契约保持，不为“低GC”直接返回内部集合。

### 8.4 战斗与其他账本必须守住的边界

固定战斗：BattleSystem.OnFinished 先用当前 Runtime 的 HasFinished/CaptureFinishedReport 验证真实完成身份，再调用 SettleFight；所有路实际播放完后才可结算。首次奖励、普通奖励、passedStages、lastFight、fightReceipts 在同一个 next 中提交；回写传入 report 的奖励展示字段在 Commit 后。先后完成 A/B，再收到 A，不得覆盖 B。

随机战斗：RecordRandomAssembly 在实际集结就绪消费既有喇叭、写 assembly/attemptId/status，并冻结税率；same-attempt 换阵只更新 assembly、不再收费或改税率。SettleRandomFight 使用已保存的 current.assembly.Capture，TaxEntity.AccrueBattleIncome 在同一 next 内分个人收入/待交税；事件 Reward/Available、胜利计数、场次收据和 lastFight 同存。打赢不等于手动领取随机事件奖励，也不等于税已送达；CancelRandomAssembly 不退款、不发收入。

税/旅店/医院：SubmitHeroTax 保持真实到税点及原等待之后提交；ReceiveTax/ReceiveInnIncome 的收据、扣 ledger、加玩家钱同存；医院与旅店飞币完成、铁匠到柜台 0.5 秒成交与后续 2 秒反馈沿原执行器，不能为了归类把业务变成点击立即修改。

铁匠：保留 CompleteEquipmentPurchase 的 inn/healing/tax/dispatch 占用复核、forge.CompletePurchase(next,purchaseId)→Commit→MarkPurchaseCommitted 顺序。Sell 的现有异步预约不因 ExecuteBlacksmith 返回 0 就提前保存/发任务进度。招募六人补齐、既有随机流、首招自动部署及重复转片规则保持；本批不改规则版本、配置、掉落或新手数值。

### 8.5 旧档要求

不改 `home.homeentity.village` / opening 的现有 StorageKey 生成结果，不重命名 Save 类型/属性、删除 legacy 字段或改 JSON 构造键。构造中的随机 Assembled→Available 恢复、额外英雄钱包、settlementLevel=0、innEnergyInitialized、inn==null 迁移沿现有执行顺序保留；本批不合并这些保存步骤，以免改变故障边界。

同时覆盖当前完整档和实际旧档（无 settlementLevel / 无 inn / 旧 FightReport v2 / 已领奖/已税金提交 / 首招缺人）。语义比较需包含所有旧字段、收据集合、余额与最后战报；不能把 JSON 属性顺序差异判成数据损坏，也不能只比较“能反序列化”。

## 9. Unity 资产、制作脚本和反射迁移

### 9.1 已核对的现有资产

按五类脚本的实际 .meta GUID 搜索 prefab/scene，找到：

- `Assets/Scenes/Home.unity`：HomeScene。
- `Assets/Data/Widgets/Battle/UIFight.prefab`：BattlePassageView（嵌入的 UIBattlePassage 实例/覆盖）。
- `Assets/Data/Scenes/FirstBattle/map_0.prefab`、`map_11.prefab`：BattleLaneView。

独立 `Assets/Data/Widgets/Battle/UIBattlePassage.prefab` 是制作器读取的结构模板，当前不含同一 Passage script GUID；它同样要纳入重建校验，不能只迁 UIFight 的现成实例后声称来源可重建。HomeSystem/HomeVillageEntity 不是序列化场景组件，相关 partial 的源码 GUID 仍保留。

### 9.2 必须同步的现行制作/检查入口

下面是本批工具迁移的确定范围；精确 field 和原始行号见 authoring-property-evidence。以目标组件选择 SerializeObject，而不是为兼容旧脚本在父组件保留一份僵尸字段。

|入口（均在 Assets/Editor，省略 .cs）|需要同步的具体依赖|
|---|---|
|MiniwowBattlePassageSetup|Install 创建/查找 Passage；Link/One/Many/SetArray 写几乎全部表现字段。改成四个具体组件分别绑定；不把新组件加在会被 gather/panel.SetActive(false) 关闭的节点上导致出发 Coroutine 中断|
|MiniwowBattlePartyPresentationSetup|RequiredPassage / ApplyPassage / RepairRewards；集结 partyControls、partyHeads/Frames/Shields/Levels、多人 roster 与结果奖励绑定分到 Gather/Outcome/HUD；保留原输入 bindings.json 与源资源哈希|
|MiniwowBattleMemberHudSetup / MiniwowBattleBossHealthSetup|routeDetails/routeMembers/routeHeadings 与 bossMeters/bossTitles 转为 Hud SerializedObject；不得误迁 meter 自身 trail/red/font 等字段|
|MiniwowBattleTransitionSetup / MiniwowBattleResultSetup / MiniwowBattleRouteSetup|Transition 的 entryLoadingFade/Hold/irisTemplate 留 Passage；Result 的奖励/任务/统计字段转 Outcome；Route 的 seals/outcome clips/Boss reveal 转 HUD|
|MiniwowBattleSceneSetup / MiniwowBattlePresentationSetup / MiniwowBattleFidelitySetup / MiniwowBattleNumberSetup|camera/rooms/monsterModels 保留 Lane；cast/hit/projectile prefab 等写 Effects；依赖链中调用 PassageSetup 的入口必须走新完整装配，不丢原 source geometry/material import|
|MiniwowFixedBattleSetup / MiniwowGrowthBattleSetup / MiniwowDungeonTaxSetup|两个 room prefab、randomRoom、扩大模型/技能表、奖励 art 补丁；Effects 映射必须在 map_0/map_11 都绑定；不能仅迁首关|
|MiniwowTownSetup / MiniwowPlayerSetup / MiniwowMainSceneSetup|创建 HomeScene 与旧相机、sceneCamera/cameraControls/joystick/actors/playerNavigation；改装配 Input/Camera，保留 agent 与恢复 NavMeshData；HomeSceneCamera 不再被“关闭旧拖拽”的历史行永久禁用新跟随|
|MiniwowPrebattleSetup / MiniwowCampfireSetup|npcSelections 等场景引用仍归 HomeScene；集结 camera/points 与输入绑定分开处理，不能改变原场景位置|
|MiniwowInnSystemSetup / MiniwowEquipmentPurchaseSetup / MiniwowTaxSetup / MiniwowBuildingMarkerSetup / MiniwowHospitalSetup / MiniwowVillageSetup|读取 HomeScene 的 sceneCamera/actors、inn/tax/counter/hospital 挂点；保留在 Scene 的字段维持原写入，移到 Input 的 collider 要同步；读取相机改从明确 Camera 组件，不能反射 Input 的内部引用|
|MiniwowRecruitSetup / MiniwowAuctionSetup / MiniwowPriestSetup / MiniwowSecondRescueSetup / MiniwowThirdRescueSetup / MiniwowOpeningSetup / MiniwowHeroRewardSetup|Scene actors 与开场/招募 authoring 仍用原集合；复查安装顺序，不重复创建 Input 或覆盖相机绑定；未迁字段保持原路径|
|MiniwowUiAdaptationSetup|原 Lane.target 的反射与 room 模板位置仍有效；Passage.entryLoadingFade 仍有效；新增 HUD/Outcome 所属节点的布局预览要初始化正确阶段，不能只 Find 原 Passage 字段|

检查/采集工具同步：MiniwowBattleGatheringGeometry（marchers/mage/portalLeadIn/portalEffect/gatheringHeads→Gather）、MiniwowBattlePartyAudit（分组字段→对应组件）、MiniwowBattleNumberProbe / HitReactionProbe / RoomFlowProbe / SpeedProbe / SessionProbe（Effects 集合迁出、Lane 状态保留）、MiniwowPartyBattleProbe（Report/Lane 语义保持）。

Home 探针：MiniwowPlayerProbe/TownProbe/SessionProbe/OpeningProbe/HomeProbe/PrebattleProbe/FacilityProbe/HospitalProbe/IncomeRecruitProbe 中原 Begin/Move/CancelPointer/AcceptsInput/gesture 状态查询要转 Input；HomeProbe.Pan 保留现有显式 Camera 方法。HomeVillage 的 Shop/Recruit 签名调用探针和旧档往返探针同步。

`tools/battle-structure/BattleStructureControls.cs` 反射 `deployedReport/partyControls`，`BattleStructureReview.cs`、`tools/home-structure/HomeStructureReview.cs`，`chapter-one-closeout/acceptance/observers/` 下当前可执行观察器，以及 dungeon-tax / equipment-purchase / inn / growth / multi-party / next-capability 的现行 ReviewObserver 必须按新的字段 owner 更新。不要把历史 `base/modified/candidate`、`*.before.cs`、`observer-source-snapshot`、旧 raw report 当成现行工具批量替换；保留其历史证据，在现行 runner 的明确源入口更新。实施前用 git ls-files+rg 再核当前 runner 实际引用，发现仍在运行旧副本时先改入口再验收，不添加运行时兼容字段掩盖。

### 9.3 原生、幂等、可审计的迁移步骤

本轮不执行。实施时在 `Assets/Editor/MiniwowPresentationOwnershipMigration.cs` 建立本次专用原生迁移器，使用固定资产列表和字段映射，提供 dry-run / apply / verify。只服务这次引用迁移，不增加迁移插件、自动发现、版本注册或通用转换接口。

1. 验证明确目标 Unity 工程身份及干净 Edit Mode；记录四个资产的 GUID、原脚本 GUID、组件 GlobalObjectId、每个迁移字段的类型/数组长度/对象引用。脚本路径移动一律 AssetDatabase.MoveAsset 保留 .meta；新增脚本由 Unity 导入产生 GUID，不手写 YAML/meta。
2. 编码过渡阶段保留旧组件待迁字段使 SerializedObject 能读旧值；新增目标组件与绑定，先通过编译。旧字段只用于迁移读值、无运行时消费者，不进入最终提交。FormerlySerializedAs 不能自动完成跨组件迁移，不将它当替代步骤。
3. dry-run 输出显式映射：`asset/GUID/sourceComponent/sourceProperty→targetComponent/targetProperty`，含引用 GlobalObjectId/数组值、将创建或复用的组件、原始 source art 参数；检查目标同名已绑定且值不一致时明确失败，不覆盖用户改动。
4. 用 PrefabUtility.LoadPrefabContents / SerializedObject / SerializedProperty 复制字段值并保存 UIFight、map_0、map_11；Home.unity 用 EditorSceneManager 原生打开/修改/保存，Input/Camera 保持原对象相对层级。保留 prefab 内原节点、动画路径与已有组件 GUID/FileID；不要 Unpack 现有 nested prefab 来避开引用问题。
5. 立即 verify 比较旧→新每项绑定，检查非空、数组顺序、source model/skill key 对齐、无 missing scripts、所有 UI 目标位于正确阶段层；多成员 15 槽与三路、Boss、source/legacy 效果均覆盖。Prefab 与场景实例记录分开输出。
6. 更新全部现行制作/修复/探针后，先在复制资产/临时隔离输出执行原制作链 dry-run 和重建验证，不在玩家工程盲跑历史 destructive setup。按现有 first-battle 和后续补丁的实际调用顺序运行原链，并应用既有 UI adaptation 后处理；新结果的业务绑定和 source 哈希必须与迁移后资产一致。
7. 在临时产物验证第二次 apply 不创建额外组件、不修改绑定/资产；迁移器用“目标字段已存在且与原值一致”识别已迁移状态，不写运行时 migration bool。任一缺失引用/映射歧义必须失败并给原字段身份，不自动查找兜底。
8. 验证后删除过渡旧字段、重新编译，重跑 verify 与原制作链重建。此时 verify 读取第1/3步已保存的字段映射与基线 manifest（源资产/组件身份、原字段类型/值/引用、目标字段），按记录核对当前目标组件及重建结果，不再尝试反射或 SerializedObject 读取已删除的旧字段。缺基线或目标值不符明确失败；保留 manifest 及其哈希，使最终 verify 与已完成状态下的幂等检查可独立复现。final diff 不得残留父子重复 UI 引用、旧字段兼容包装、手改 YAML、手改生成代码。受影响源码包/当前制作文档路径清单随本批更新；不发布数据库模板或构建资源包，除非另有明确交付要求。

保存 dry-run/apply/verify、第二次 apply、重建后绑定 diff 的原始 JSON/CLI 输出。可重建性是本批完成条件，不能只证明当前 prefab 可以运行。

## 10. 本批内部实施依赖顺序

以下是一批工作的内部顺序，不是五次审批，也不省略任一类的交付。

1. 冻结本场/旧档/资源基线与工具映射；先补必要回归观察器，保留完整输入，不动玩家真实档。
2. 完成 Village→Shop/Recruit 的候选规则归位、Home 的明确恢复/会话查询及资源刷新入口；验证单 Commit 和旧档。Scene 的初始化快照保持原样，System 的会话资格与同次刷新使用明确输入消除冗余快照。
3. 完成 HomeResidentGuide、HomeSceneInput、既有 HomeSceneCamera 的职责迁移，并调整 HomeRuntime 集成、Home.unity 与制作链；保持 HomeReady/同步事件/释放契约。
4. 完成 BattleLaneEffects、Lane 字典清理和两个 room prefab 的原生绑定；先验证同一报告/速度与退出，然后接 Passage 三表现组件及 UIFight 输入桥、相机/转场连通。
5. 移除临时迁移字段，统一所有现行制作/探针/runner，执行资源重建与幂等校验；最后一次全项目代码/架构、编译、运行差异回归及独立审阅。

实现者可以在局部工作树连续编译，但最终交付必须包括这五步全部内容。职责变更涉及的相邻方法/资产/工具属于必要联动，不扩展新玩法、规则数值或全工程格式化。

## 11. 验证矩阵与完成条件

这是实施阶段必须完成的验证；本研究轮没有宣称其中的 Unity/运行项已经通过。测试/探针针对所有权、时序和账本不变量，不为每个搬出的转发方法写镜像单元测试。

|维度|必验案例|通过条件/证据|
|---|---|---|
|代码与架构|`gamecli verify code --project p-fac9bb57-0a72-4db3-9f48-7d42e95f37a3`；Battle/Home 局部复核；`verify architecture --project ...`；Unity 编译和 Console|全项目手写脚本范围 error=0；保存规则版本/SHA及架构静态覆盖限制；无具体业务 System 交叉引用；私有 camelCase/summary/成员顺序/Binding 均符合现规范|
|原生迁移|四资产、结构模板、两种 room、所有新增组件；第二次 apply；复制资产按当前完整来源链重建|GUID/引用/数组/节点动画路径正确；无 missing scripts/重复组件/空必需引用；第二次无变更；来源重建绑定语义一致|
|Home 生命周期|正常登录→HomeReady；主 UI/开场 UI 加载失败；初始化中返回；连续重开；关场景后旧页面回调|只有 HomeSystem 关闭/创建其 Runtime/UI；初始化句柄清理；无新 ready/generation；最终 Runtime Stopped，残留 Input/Camera/导航注册=0|
|Home 输入|鼠标/单指/多指、按下 UI 阻挡、拖过 UI、放开阻挡、取消/失焦/暂停/关闭页面；自动导航时手动接管|与现有规则一致；同一 gesture 不被独立组件重复采样；场景关闭后逻辑输入归零；任务 action 仅匹配者取消|
|Home 相机/遮挡|玩家移动、设施进入/退出、集结开始/ready/取消、付费就餐隐藏、主界面 reward 覆盖；HomeProbe 显式 Pan|同一相机只有一个跟随时钟；zoom 原值还原；不激活旧拖拽 Update；标记与奖励遮挡正确；Shape 隐藏不重置实体|
|出生恢复|authored/player/healing/explore/recruit/dispatch/dining/leaving 及多条件同角色；每个阶段不可达/缺挂点|完全按原六步优先级，2/3 米和各 filter 相同；原来应失败的中间步骤仍失败；无 Entity 场景/导航引用|
|居民任务导航|正常/取消/替换/手动接管；系统延后激活；Tax accepted=false；旧 HomeFacilityOpened/旧 action 回调|到达→系统安装→UI 就绪→Complete 顺序保持；失败恰好一次；旧 action 不打开/关闭新页，不新增请求代次|
|集结|三路首关及已交付多人；不同 displayOrder/换阵；职业筛选、选择 ownedHero；真实走到集结点才 ready；assembly-only|同 instanceId 角色/模型/生命与原阵容一致；同 attempt 预算与收费不变；只集结的配置不伪造后续战斗|
|出发与转场|逐人跳跃/出发，ScreenFocus 两帧边界、固定 hold、房间创建后淡出；中途取消/关闭|时序不因组件失活停止或提前；关闭停止所有 Coroutine，世界 mage/portal/material 不残留|
|战报播放|同一冻结报告 1×/2×、动作中切速、Boss 出生/死亡、单目标/多目标、source/legacy 投射物、治疗/闪避/连击|有序目标和生命结果完全相同；动作等待 nextDamage+Spine Complete+duration；飞弹/粒子不推进游标；无双倍时间乘数|
|HUD 独立时钟|Boss 通知/血条、成员详情自动折叠与手动展开、路结果 0.4 秒、最终离场|UI 计时独立于战斗倍速；route-ready 与 finished 保持两个真实信号；动态血条与冻结 maxHP 正确|
|战斗关闭|入场、动作、投射物、换房、Boss 死亡、结果、回城各阶段关闭；A关后B开再到A旧回调|所有 TrackEntry/Sequence 先退役；Effects 不再 Tick；page 血条归还、RT 最后释放；旧 owner 不动新场次|
|固定/随机账本|结算前不通关；胜/败/中退；A/B 后重发 A；same-attempt 换阵；随机赢后手动领奖；交税/领奖重复|成本/产出/ledger/收据同一次 Commit；最后战报不倒退；费用只收一次、无自动领取/重复税；已交付首关条件/任务400金币保持原配置|
|商店/招募/服务|无钱/限购/非法数量/checked 边界；取消与重复确认；首招/六人缺失旧档/重复转片；重复确认结果；医院/旅店/铁匠实际到达链|商店 InvalidQuantity/SoldOut/NoGold 路径均不进入 Snapshot/JSON克隆且无写入；成本溢出在克隆前、产出/累计溢出不提交；成功一次 Snapshot/Commit；旧 receipts 与 pending顺序一致；直接推进 Inn 无变化不复制/保存；铁匠0.5秒成交与2秒反馈不被省略|
|存档兼容|真实旧整档、FightReport Capture/往返、旧v2、无inn/level/额外英雄钱包、已发奖励和税/旅店收据|键与JSON契约不变；完整语义 diff 无丢失；新状态重开恢复同一结果，不只验证可反序列化|
|UI适配|1920/2400及安全区代表运行，2160/2340几何复核|HUD/结果/转场/集结不遮关键控件、不变形；不为每高度重跑全部游戏链；保留实际录像/截图差异证据|

独立验收采用 Battle 对应 acceptance 和 Home/Actor 适用要求，由非实现者执行。缺陷退回开发，不在验收中直接改生产交付。复用有效原录像验证未变部分，按改变的流程/画面/账本做差异复验，不把旧历史通过报告当新版本运行证据。

## 12. 分配变化与风险预算

|位置|预期变化|必须实际测量/限制|
|---|---|---|
|Lane.Tick modelRoots LINQ|通过销毁入口 Remove，去掉每帧 Where+ToArray|确认 Unity 延迟 Destroy 不再依赖下一帧清扫，Boss 死亡尚未结束时不得提前删除|
|特效提取|新增组件每个 room 一个；集合从 Lane 搬到 Effects，不重复建立|Instantiate/Particle/GetComponentsInChildren/字符串飘字/Spine/DOTween 原分配仍在，不宣称零分配|
|Passage 拆分|组件/一次按钮绑定略增，原数组和世界实例迁移|不在 Tick 中排序 roster 或每帧 BindParty；跨组件回调按实例绑定一次，不每帧 lambda；关闭重开不叠监听|
|HomeSystem.RefreshVillage|减少一次 HomeSnapshot JSON往返；HasResidentConversation 不再克隆整村|主 UI 仍接脱离副本；未删快照的其他消费者不夸大收益|
|出生恢复与输入|保留原初始化快照及 PointerEventData 创建方式|只调整职责，预期不改变这些路径的分配；不新增阶段流程、枚举游标或缓存同步|
|Village Snapshot/Commit|普通交易继续 JSON复制/序列化；Inn无变化保留直接路径|这部分可能仍是大头，不为本轮分层改成写时复制、压缩存档或周期合并保存|

Profiler 用同报告、同镜头、同已加载资源条件采集热身后窗口，分离 steady Tick、单次入场、动作粒子、交易提交和回收峰值，记录 GC.Alloc/调用栈及耗时。先确认哪条改动减少哪种分配；不以总帧均值掩盖多目标施法和回城尖峰。没有新回归就停止扩测，不为了文档好看重复全链。

主要风险是资源字段跨组件迁移、UI父节点失活导致 Coroutine 停止、不同时间域被合并、候选 next 被误换为 live state、来源工具重建旧字段。相应的具体检查已列入本批矩阵，不靠额外 defensive bool、事件层或 watchdog 修补。

## 13. 不采用的方案与剩余查证

不采用逐类统一拆三层、把 partial 政名即称解耦、每领域独立存档仓库、全村事务 Action/接口包装、全局刷新事件总线、无消费者的 createdFrame、按行数抽通用曲线工具、把 Lane 游标/Spine/房间序列分别交给多个相互持有的 owner。理由是这些增加状态/分配/调用链而没有当前必要能力缺口。

不把完整结算归 BattleOutcomeView 或 BattleSystem；不把 HomeRuntime 变成另一个 HomeSystem；不拆掉统一 Commit 或 Home 的会话/UI owner。实施完成必须以实际规则回归和资源迁移证据证明五类都已按本方案处理；本研究轮尚未执行这些验证。不以“仍然很长”说明尚未完成，也不以“文件已拆”说明已经完成。

实施前/实施中仍需查证的真实缺口：

1. 本轮没有 Unity 实例化后的 SerializedObject/GlobalObjectId 实测；资产 GUID 搜索确认静态持有者，嵌套 prefab override 的实际迁移差异须由 dry-run 返回。原生迁移器需先验证旧值读取与新组件不受 gather.SetActive(false) 影响。
2. 现行 tools runner 对历史源码副本的实际选择需要按实施时入口再核；本轮引用库存覆盖已跟踪代码，但没有逐个执行制作/验收工具，也不授权对真实存档运行探针。
3. 拆组件后的 Spine/粒子/DOTween 调度顺序须在目标编译与运行录像中确认；已列分配改动用相同条件采样验证，不将未经核实的分配猜测扩成缓存或 NonAlloc 改造。
4. 源码漂移未消除；如本批确需修改共享研究结论，应先审对应变化、更新结论再刷新 baseline，不为本方案绿灯批量更新559个条目的哈希。

这些是实施验证工作，不是需要用户再次选择常规实现路线的问题。完成交付必须给出五类最终职责表、相邻代码/资产/制作链完整变更、原始检查输出、运行与账本证据、真实尚未通过项；不得只提交一个局部拆分类作为本方案的完成结果。
