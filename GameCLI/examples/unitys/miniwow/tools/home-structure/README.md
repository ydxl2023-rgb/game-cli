# Home目录统计与职责整理

**2026-12-08迁移实施完成，待主会话最终独立签署：**见[交付](DELIVERY.md)、[机制契约](MECHANISMS.md)、[最终候选](FINAL-CANDIDATE.json)。以下保留统计与迁移前评审历史。

基线：`331c4d73`（Battle迁移已提交），开工工作区干净。本轮仅统计 `client/Assets/Scripts/Systems/Home/` 并重点阅读实际职责，不迁移源码、资源、配置或存档，不运行Unity、不提交Git。

**功能边界复核已补齐**：共享存档归Home不代表业务规则都留Home。应迁往Hero、Building、Opening、Tax及Hospital/Recruit的文件和方法，见 [功能归属补充复核](FUNCTIONAL-BOUNDARIES.md)。该结论覆盖初盘中偏保守的保留建议；逐文件清单已更新。

**独立评审结论：方向部分合理，需按混合职责及生命周期修订。** 16份是候选来源而非已确定可整搬文件。Opening通用奖励、Tax会话运行、招募ActivateReward和世界动作提交契约的修订，已纳入补充复核；实际证据与逐项决策见 [独立评审](INDEPENDENT-REVIEW.md)。

## 1. 文件规模

|位置|C#文件|物理行数|
|---|---:|---:|
|Home根目录|20|5829|
|Common|4|271|
|Scene|10|2386|
|UI|14|2300|
|VM|10|559|
|合计|58|11345|

行数包含注释与空行；58个源码均有meta。UI的14个文件包含UIHomeOpening的5份partial，不能理解为14个独立页面。源码/类型、行数、SHA256、GUID及逐文件建议见 [INVENTORY.json](INVENTORY.json) 和 [FILE-MAPPING.csv](FILE-MAPPING.csv)。类型声明盘点不等于全源码方法审计。

跨partial合计：HomeSystem为1229行，HomeVillageEntity为1596行，UIHomeOpening为1062行。单文件最大的HomeScene为1184行。文件长不能单独作为拆分理由。

## 2. 按实际职责分组

以下是统计分组，不是建议新增九层目录。

|职责|文件|行数|主要内容|
|---|---:|---:|---|
|主页与会话|7|2157|HomeSystem、HomeRuntime、HomeEntity、主页和入口UI/VM|
|共享事务与建筑/英雄实体|7|2071|HomeVillageEntity及partial、BuildingEntity、HeroEntity与集合|
|主场景、导航与建筑入口|7|2291|HomeScene、原生导航、NPC交互、HomeVillageRuntime、世界入口UI/VM|
|跨系统世界接入|8|1455|旅店、探索、购装、税金的真实路线和世界反馈|
|开场剧情与操作表现|9|2064|开场状态、执行、场景、UIHomeOpening各partial与VM|
|招募世界表现|4|265|招募场景绑定、角色展示、世界入口|
|村庄升级与建筑升级编排|5|429|Settlement页、升级结果、HomeSystem.Settlement|
|税金页面与编排|7|342|HomeSystem.Tax及税金/记录UI与VM|
|Home公共组件|4|271|安全区、弹窗适配、操作箭头、主城镜头|

## 3. Home保留的实际职责

- **Home / HomeSystem / HomeEntity / HomeRuntime**：是主城会话、HUD、角色集合与场景生命周期的实际持有者，目录和类型名成立。System10003不因目录整理改ID；不将Home整体改成World，也不把rpg3x的World目录例外自动套给Miniwow。
- **Home/Scene**：HomeScene、导航、NPC选择与序列化世界引用符合产品已确认约定；无需为了统一根目录把Scene全部拍平。
- **HomeInnRuntime、HomeExploreDispatchRuntime、HomeEquipmentPurchaseRuntime、HomeTaxRuntime及相关Scene View**：负责既有Home角色的路线、到达通知、隐藏/显示、柜台/恢复反馈和场景取消，保留Home归属。旅店服务由InnSystem/InnEntity调度；医院页面与治疗时钟由HospitalSystem持有；不能因为文件名含Inn或Purchase便整文件搬给业务系统。
- **HomeVillageEntity与HomeVillageSave**：保留跨系统经济/存档聚合所有权。Snapshot→业务Entity复核→Commit保持库存、个人金币、收入、行动力与收据一起保存；领域规则应放回对应功能，Home只保留必要事务适配。
- **建筑和英雄聚合持有**：HomeVillageEntity继续持有建筑/英雄实例，不要求实体源码也放Home。BuildingEntity建议归Building，HeroEntity/集合建议归Hero；医院治疗规则先从HeroEntity抽回Hospital，避免把整个英雄集合归给某个消费者。
- **世界表现与村庄等级**：HomeRecruitScene/Runtime和通用世界入口留Home；村庄等级/HUD仍属主城。开场业务/专属页面建议归Opening，税金页面/规则建议归Tax；其System编排需要实际转移，不能只搬partial文件。

## 4. 有实际依据的整理项

|当前对象|建议|证据及边界|
|---|---|---|
|UIHomeHospitalEntry / VMHomeHospitalEntry|改为UIHomeBuildingEntries / VMHomeBuildingEntries，仍在Home/UI与VM|Widget的LateUpdate同时投影医院、旅店、商人、铁匠、税所；Bind及OnMerchantClick/OnForgeClick/OnHotelClick/OnTaxClick响应不同建筑。Hospital已不足以描述整个页面。预制同步改名并保留GUID；医院专用事件与VM字段不作全局替换|
|BuildingEntity.cs中的HomeHospitalService|随BuildingEntity归Building，并提取为BuildingService.cs / BuildingService|GetServices按当前建筑等级读取全部食物或药品，InnEntity/UIInn和医院均消费同一DTO。保留buildingId/materialId/productId/price/seconds/recoveryPercent及价格、减时算法，文档改为实际通用语义|
|Home/Common/HomeSafeArea|迁到Scripts/Common/ViewportSafeArea.cs，并改名ViewportSafeArea|纯RectTransform/Screen安全区组件；GUID实际被Home的3个、Explore的4个正式预制引用。无需依赖Home生命周期。保持GUID和锚点算法|
|Home/Common/HomeOperationArrow|迁到Scripts/Common/OperationArrowRenderer.cs，并改名OperationArrowRenderer|原生粒子→RenderTexture→RawImage的独立渲染组件；Home/UIHomeOpening和Recruit/UIHeroReward两个正式预制实际引用。保留渲染和销毁所有权|
|HomeScene.cs中的TownActorBinding|改名HomeActorBinding，文件仍属HomeScene|它绑定当前Home角色并处理集结/用餐时显隐，Town是旧实现名称；不因此改原Town资源目录或原包来源命名|
|HomeVillageDungeon.cs|税金DTO/领域规则归Tax，Home保留随机战斗与税金的统一事务适配|当前292行同时有税金DTO/查询/到达提交/领取和随机事件/集结/战斗结算。不能只拆partial却不分领域职责；涉及随机收入与扣税的原子方法不能拆成两个提交|

命名与跨系统复用项已核实；功能归属补充复核还提出16份现有源码迁往其他功能目录，以及混合文件中的规则/编排提取。初盘的“8份整理、其余50份保留”不再作为最终建议。这里没有实施迁移，文件/方法边界见补充复核与逐文件清单。

全局 `Scripts/Common`、系统级 `Systems/Common` 和 `Home/Common` 的分层本身合理。上述两个组件迁往全局Common，是因为实际跨系统复用与无业务依赖，不因为Common目录重名。HomePopupFit目前只在三个Home页使用，HomeSceneCamera只在Home.unity使用，均保留。现有SafeAreaLayout是“多区域映射并保留动画层级/原锚点”，HomeSafeArea是“当前RectTransform直接映射安全区”，不得按相似名称直接合并替换。

## 5. 大文件与存档风险

HomeVillageEntity主文件1127行包含部署、招募、探索、医院、旅店、铁匠和任务奖励等操作；应先区分领域规则与统一事务适配，将规则迁回功能目录。保留的薄事务适配可按方法域整理partial，字段/存档所有权保持。此处尚未完成所有方法逐行审计，不给出未经核实的整块移动方案。HomeSystem903行与HomeScene1184行同样先看生命周期和状态持有者，不按行数拆管理器或新建框架。

最高风险不是普通文件移动，而是改动 `StorageKey.For<HomeSystem, HomeEntity>` 两处归属。当前键为 `home.homeentity.village` 和 `home.homeentity.opening`；改类名、属性或生成方式可能读到空档。迁移时需锁定这些键、HomeVillageSave JSON字段、英雄身份与个人钱包、旧旅店deadline和战报/税金收据；不能靠重建角色或补值掩盖断链。

## 6. 场景与资源关联

真正主城场景为 **Assets/Scenes/Home.unity**，propScene ID10002；App.unity为启动场景，ID10001。HomeRuntime从配置取得路径，负责加法加载/卸载；源码目录Home不是旅店目录。

`Assets/Data/Widgets/Home/`下共有194个非meta资源文件、207个meta（含子目录meta），13个prefab，包含主UI、世界入口、开场/剧情、村庄等级、税金和嵌套展示。主HUD为UIHome.prefab，拟改名的世界入口为UIHomeHospitalEntry.prefab。目录中存在TaskBar等资源不能只凭名称判定业务所有权；本次没有对全部资源及所有依赖逐项审计。

主城环境/导航与角色原资源另在Data/Scenes/Home、Town等目录，原Town来源路径不等于残留TownSystem，不在本次统计中自动改名。

## 7. 已读依据与后续验收边界

重点实际阅读：HomeSystem.OnActive/InstallHome/UninstallHome/OpenHome/OnOpeningOpened，HomeRuntime.OnReadyEnter/OnReadyUpdate/OnUnloadEnter/Reconcile，HomeScene.Release/世界投影与导航接口，HomeVillageRuntime.Tick/Release，HomeInnRuntime.Tick/Clear，HomeExploreDispatchRuntime.Tick，HomeVillageEntity.Snapshot/ExecuteInn/ExecuteBlacksmith/CompleteEquipmentPurchase/Commit，BuildingEntity.GetServices，HeroEntity/集合，世界入口Bind/LateUpdate/各建筑点击，以及税金/升级partial。

参考development HomeSystem.OnActive/OnDetive/Refresh用于对照事件、Widget和Entity分工；目标RuntimeManager.CreateRuntime/DestroyRuntime/DestroyWhenStopped负责真实资源生命周期，目标Home继续沿用其已有异步场景处理。当前源码漂移结果仍stale（559文件、196变化），未刷新基线；旧参考中不符合现规范的lambda订阅等不是新实现模板。

若后续实施上述整理，须用AssetDatabase/UnityCLI保留源码、预制GUID；维护制作器、资源路径、生成绑定和当前工具；保留VM字段顺序、原始历史证据和最新用户存档。受影响验收包括登录→Home就绪/卸载、Home/Explore安全区与真实点击、开场/招募箭头开关清理、所有建筑入口/标记/收入飞币、旅店导航与已付费恢复、旧档/税金/随机战报事务，以及当前代码/架构检查和Unity编译。纯目录统计阶段未执行这些运行验收，也未重新宣称任何系统功能通过。
