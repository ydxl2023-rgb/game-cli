# MW-067 业务与建筑世界机制对应

本文件由 A 线业务实现者维护。实现位置为 A 离线产品；唯一 Unity 集成、源表正式编辑导出与实跑由主 Agent 完成。此记录和静态检查不属于独立验收签字。

## 逐方法与数据对应

|实际阅读的原方法/字段|目标与提交点|沿用与必要差异|必要用例|
|---|---|---|---|
|`BuildingData.LevelId/NextBuildingLevelCfg/IsMax/IsUnlock/GetMaxLevelId`|`BuildingEntity.Level/GetUpgradeStatus`；`HomeVillageSave.buildings` 唯一状态|原 `buildingId*1000+level` 与下一行机制；区分缺失中间配置和末级，不把未配置当免费建造|0→1、1→2、18/200末级、缺当前/中间/首级|
|`BuildingProxy.UpgradeBuilding/ConstructBuilding/AchieveUpgradeCost/CanUpgrade`|`BuildingEntity.Upgrade` → `HomeVillageEntity.UpgradeBuilding` → 原 `Snapshot/Commit`|原下一等级条件、成本、零业务时长。离线替代服务端原子事务；重复 ItemID 先聚合；显示等级作为事务输入，重复/过期拒绝；目标LevelID收据与扣料/等级同档提交|缺料不变、聚合成本、不连升、过期确认、重开/完整重启|
|`PlayerProxy.IsMeetCondition` 单条/列表重载|`BuildingEntity.IsRequirementMet/GetUpgradeRequirements`；读取 tasks、passedStages、explore.unlockedAreas、settlementLevel 的现有权威所有者|原 MapId/ChapterTask/GuildLevel/PassedBoss 四类逐参数求值；不复制通关和区域集合；未知类型不沿原默认放行|四类满足/不满足、混合条件、Feature不可用|
|`PlayerProxy.RequestGuildLevelUpgrade/RegisterRedDot`|`HomeVillageEntity.CanUpgradeSettlement/UpgradeSettlement(tasks,expectedLevel)` → 同一个 `Commit`|原下一村落行条件与 NeedItem；沿用既有余额与任务奖励收据；增加显式显示等级输入防重复。现有无显示等级重载仅兼容旧调用；新UI使用新重载|39级配置、1→2自然链、不足、满级、重复/过期、旧档|
|`UIShopUpgradeView.OnShow` 的旧/新 `ForgeEffect.NormalFormula.Except`|`BuildingEntity.GetNormalFormula/GetAddedNormalFormula`|原顺序及差集；未建为零配方。完整后继装备制造未在这里实现；已有武器消费者必须由 UI 开发包同步读此输出|首建所有新增、不同档差集、重复刷新不再解锁|
|原 `CostEffect.PricePct/CutCdSec/PeopleNum/Goods`，现 `BuildingEntity.GetServices`、Inn/Hospital `CheckService/Start...`|沿原价格/时长/容量消费者；付费服务仍用已冻结访问记录|不在升级中重置旅店/医院生产、已付费截止时间、实际HP或队列|在途升级保留、首级/跨档/200级、旅店医院容量/价格/减时|
|原主线 `tbchaptertask.TaskId` → `tbtask.BuildingUpLevelTo/GuildLevelTo`|`VillageTaskObservations.ReportProgress`；既有 `TaskEntity.Apply` 参数匹配与绝对值观察|遍历配置建筑身份广播当前真实等级，不按任务ID完成。村落广播唯一实际等级；恢复后可重放；任务奖励仍由既有Task规则提交|84建筑/38村落主线参数引用、先升级后发任务、重启观察|
|`BuildingGameMode.CreateBuildingModels/ConstructFinish/UpgradeFinish/SwitchModel`，`BaseBuildingController.SwitchModel`|`HomeOpeningScene.RefreshBuildingModels`；原五建筑模型引用、饰品/防具新引用|原未建 InitialModelPath、已建 level.ModelPath；18/200级复用同原模型，武器2档其余1档，不按等级制造新模型|未建/已建、武器1→2、饰品/防具入口、退出重开|
|`BaseBuildingController.PlayConstructEffect` 与 `CreateConstructCountDownCom`|`HomeBuildingWorldView` 3秒表现，`TryGetConstruction` 与原 PeopleBubble 挂点|原3秒烟效与倒计时后切模型；业务 BuildSeconds 仍0。不是升级队列/加速/退款计时。首次医院沿原已签流程不重复烟效|五建筑首建模型/烟效/倒计时，退出/取消表现清理|
|`BuildingProxy.OnBuildingConstructFinish/ShowUpgradeView`|世界3秒与UI `PopupDelayMilliseconds/1000` 帧数并行|源先 Notify ConstructCountDown 再立即启动结果延迟，首锻造 14000/1000=14帧；不是14秒，也不是3秒后再14帧。3秒后才源 ConstructFinish 切模型|首建结果原顺序；普通升级独立结果|
|`BaseBuildingController.PlayUpgradeEffect`，`tbbuilding.Effect/EffectTrans`|每建筑原 Bubble 下 `ef_ms_shengji_jianzhu`，原 Position/Rotation/Scale|源方法提供世界光效挂接机制；不把私有方法存在宣称已观察原运行调用。产品响应实际成功等级通知驱动现表现|原挂点/TRS、正确建筑、失败不播、正常释放|
|`EffectBehaviour.Initialize/Play/Update`、`EffectManager.CreateEffect/DisposeEffect`|`HomeBuildingWorldView` 源参数生命周期；作者 `OriginalDuration`|原 duration+startDelayMultiplier+max(constantMax,constantMin) 最大值。光效三 emitter 均 nonloop，2.2s。烟效空根 loop=true 但 emission=false，子发射器最大5.2s；源会因空根判loop永久不归池。产品保留3s切模型及5.2s粒子尾后释放，避免复刻空根资源泄漏；失活清理。此为明确表现资源释放适配，不改业务状态|2.2s/5.2s无残留、重播/失活/重开不累积|

## 本次实际配置范围

- 原 `tbbuildinglevel` 全表 489 行；本轮五建筑为 454 行：60002/60003/60016 各18，60017/60018各200。沿用墓地60005的10行，产品相关总计464行；其他25行不声称本轮已交付。
- 起点产品已含412行（医院200、旅店200、墓地10、武器2）。本轮补齐52个锻造等级及两种建筑身份。现有旅店/医院/墓地不是本轮重新实施。
- 原五建筑升级时间全部0。三类锻造下一等级条件为 PassedBoss；旅店/医院还使用 MapId、ChapterTask、GuildLevel。
- `tbguildlevel` 全39行原条件共38条：ChapterTask=60220一条，PassedBoss37条。NeedItem读取目标等级行。
- 村落现有 DeployHero/Tax 消费者保持。`CaptureSettlementParameters()` 由唯一实际等级生成 detached 输出：初始/上限英雄等级、供给上限、冒险队数、商品ID序列；后继能力未实现不能据此宣称可用。原说明预览与业务参数不一致时UI应显示真实参数并在主交付记录差异。
- 既有武器 `BlacksmithAction.Repair` 的聚合入口已转统一 Building 升级事务；首次医院、旅店和墓地原流程仍调用现 `Construct`，其成本改聚合并同档记录目标级收据；原首级 Level 条件为空，Feature 由既有调用方校验。
- 新 `buildingUpgradeReceipts/settlementUpgradeReceipts` 在同一 HomeVillageSave 内默认空集合。旧档不伪造过去升级收据，也不修改其他业务档、探索区域、当前HP或既有访问记录。

## 目标框架与参考工程实际方法

- 已实际读目标 `XEntity` 无参/带UID构造、Require、Destroy、implicit bool；`XEntityManager.QueryEntity<T>` 缺实体会抛，`TryGetEntity` 才有普通未找到语义。集合仍由现 HomeVillage 拥有，未添加第二实体仓库。
- 已读目标 `TaskEntity.Apply/Matches/GetObservedProgress`、`TaskCollectionEntity.IsClaimed`；任务输入是绝对值，条件类型与参数匹配，不直接完成任务。
- 已读目标 `HomeVillageEntity.Snapshot/Commit`：Json.NET 深拷贝隔离候选；PlayerPrefs.SetString+Save 先持久化再替换 state/Restore projections。增加的升级路径只使用此提交点。
- 世界作者复用实际已读 `MiniwowMainSceneSetup.ImportAssets`（原Mesh数组/原材质、现目标GUID）、`MiniwowAuctionSetup.InstallModel`（TRS/层级）、`MiniwowOpeningEffectsSetup.CreateEffect`（原native粒子模块）、`MiniwowBuildingMarkerSetup.ConfigureTitle`（原标题几何）；目标 Unity 原生 AssetDatabase/PrefabUtility/SerializedObject/EditorSceneManager 保存资源。不手写 prefab/scene/meta YAML。
- 世界资源使用序列化引用及既有预制恢复器，不新增资源加载器、缓存或EffectManager。
- 参考 development 源码漂移仍为 stale，检查记录 `checks/source-drift.json`；未刷新基线，没有把559文件清单视作逐文件审查。

## 重建输入、校验和待实跑

- `audit_configuration.py --reference-product <主产品> --product <主产品>`：对正式导出464行、39行、原成本聚合、Feature/Level条件与84/38主线引用逐参数比较。报告明确不属于运行验收。
- `prepare_world_inputs.py --reference-product <主产品> --bundles D:/sv_client/miniwow-building-source-20261211/research/downloaded-bundles`：从同版manifest验证后的模型/场景exres包恢复两建成模型；保留原模型路径、serialized file/PathID、对象及输入SHA256。新模型共20节点、18独立Mesh；2材质复用现原场景资产。
- `world-models/manifest.json` 与各模型/mesh JSON 是供现原生作者使用的中间输入；PNG/OBJ依赖在A `client/Assets/Data/Scenes/Home/BuildingGrowth`，由主集成者正式导入。此前旧Opening shader缺口已由独立Building shader修复；精确原program 1/2/24/122与五材质、原streams及七sampler对应见下方native-r02记录。ASTC→既有PNG及重生mip为明确资源重建差异，不声称原压缩二进制/全mip逐像素相同。
- 六份专属烟/公用光效由既有 `collect-effects.py` 实际恢复，13依赖；`world-effects-source.json/world-effects-imports.json` 记录精确原包、哈希、对象、纹理/mesh引用。`--reference-root/--evidence-output-root` 仅扩展离线读取/输出定位，不改变既有调用默认行为。
- 原包下载及解码缓存位于 `D:/sv_client/miniwow-building-source-20261211`；此前过长路径的部分恢复副本留A `logic/recovery` 且本目录 `.gitignore` 明确忽略。原始缓存保留本地，不能当作正式交付。
- `MiniwowBuildingWorldSetup` 复用既有 edit-mode request/Poll：`Library/GameCLI/BuildingGrowth/world.request.json`。先 `{operation:preview}`，再 `{operation:apply,manifestSha256:...,effectsSha256:...}`；原始结果 `world-result.json`。只由唯一Unity协调者发请求。Apply保留场景/预制GUID和既有resident顺序；需随后正式更新VM/Metadata。
- 离线实现者的原程序/输入/编译检查已交接；主集成者现已正式Unity编译并成功执行建筑shader原生preview/repairEffectMaterials，证据见下文。该原生制作成功不能替代独立R对修复候选的真实烟效/光效、修复支付过程、页面/生命周期及A+B联合回归；最终功能/UI过程/规范三签仍未签。


## 原生 shader 制作已完成：native-r02

主原件（本次只读，不重跑已过检查）：`client/Library/GameCLI/BuildingSystem/native-r02/growth-effects-preview.json`，SHA256 `b444107950df2ffc89c12c7c0855de65142f294a5d99498ef784ce74e089016d`；`growth-effects-apply.json`，SHA256 `2714db84062fc774422e8b757e77b8684136f4992064b526ffa53e07155f328c`。两者均 `ok=true`，对应 `previewEffectMaterials` / `repairEffectMaterials`。完整只读摘要为 [BUILDING-NATIVE-R02-READBACK.json](BUILDING-NATIVE-R02-READBACK.json)。

|实际原 shader / native 机制|当前主集成结果|完成与待R边界|
|---|---|---|
|完整keyword集合精确选择原压缩Blob内program 1/2/24/122；不是按名称或相近keyword猜选|专用SourceBuildingParticle，SHA256 `2e9a0955379cb20ac6c65b4df004e9f515df9a5ea4f0cfe5d73b51caa4700fb8`，native GUID `b9581483ec849ab47a3525191a6c917a`|原生创建/绑定完成；不重写旧Opening shader/GUID。R仍需看当前候选实际画面及Console|
|program122原主UV+custom、围绕0.5的90度mask旋转、第一mask红/第二mask alpha；program24亮度为_MaskPower+TEXCOORD1.x|五Growth材质完整重新赋uniform/texture含null/ST/keywords/queue，七sampler原生结果已产生|原程序语义移植及native制作已完成；动态旋转/UV流/亮度表现待R|
|原[Position,Normal,Color,UV,Custom1XYZW]及烟的UV2；原CustomDataModule|六prefab共60个粒子结果；六组guang原custom enabled=true，xnantiao原enabled=false，streams[0,1,3,4,34]|原模块及真实enum流复原记录可复核；不人为启用原禁用custom、不添加假流|
|program1不采depth，即使M_Smoke_16残留_UseDepthFade=1|未添加该原程序不存在的depthfade|该源选择纠正固定保留，不能从残留float推导运行特性|
|原ASTC base decode及原sampler|七PNG mip0 RGBA SHA全部与原解码顶层匹配；filter/wrap/aniso/mipBias/sRGB/mip开关对应原纹理|保留原输入与像素SHA；目标重生mip、不宣称原ASTC二进制/全mip像素相同|

冻结的离线源包 [BUILDING-SHADER-MANIFEST.json](BUILDING-SHADER-MANIFEST.json) 及 [BUILDING-SHADER-HANDOFF.md](BUILDING-SHADER-HANDOFF.md) 保持原样，记录的是制作前交接阶段。这里是完成状态补充，不回写旧封存证据。当前A离线与主集成源码字节哈希分别见 [CURRENT-A-SOURCE-HASHES.json](CURRENT-A-SOURCE-HASHES.json)；文本等价换行和共享文件语义合并均明确区分，禁止用A旧整文件覆盖当前主合并。

## 39 / 464 / 126 稳定接口补全

- 39行HomeSettlement：`CaptureSettlementParameters()`只从当前唯一settlementLevel与当前配置行取得level/deployHero/tax/heroInitLevel/heroMaxLevel/supplyMax/adventureTeamNum/goods，goods为ToArray脱离副本，不另存成长镜像；缺必需当前行按配置契约抛KeyNotFoundException，`CanUpgradeSettlement`先拒绝缺当前行。DeployHero/Tax已有实际消费者按同一真实等级读配置；五项未来消费者不因输出存在而算已实施。
- 464行HomeBuildingLevel：五类454行+复用墓地10行完整输出条件/成本/0业务时长/模型/Power/JumpGuide/CostEffect/NormalFormula/PopupDelay字段。实际外部校验使用HomeVillageEntity.GetBuildingUpgradeStatus/GetBuildingUpgradeRequirement/IsBuildingRequirementMet，由持有者传入唯一权威上下文，不向UI传任意伪造集合。升级仍经HomeVillage唯一Snapshot/Commit；旅店/医院实际GetServices的价格/时长、原容量消费者保留；已付访问/截止/队列不在升级中重建。原其余25行不在本轮交付范围。
- 126个HomeBuildingFormula身份：`GetNormalFormula(buildingId[,level])`返回原顺序脱离数组；`GetAddedNormalFormula(buildingId,previousLevel,newLevel)`返回原新旧Except差集，previousLevel=0为空。泛用建筑页与升级结果消费HomeBuildingFormula原图纸图；现武器制造通过GetRecipes交集读取已有10个BlacksmithRecipe，不能据此声称完整126配方制造已做。饰品/防具完整制造、强化等后继业务仍未实现。
- 84建筑+38村落主线参数合计122，均经`VillageTaskObservations.ReportProgress`→真实`TaskEntity.Apply`，不按任务ID完成任务；不是126图纸数。39/464/126全系统接口、现消费者与后继边界见 [../DELIVERY.md](../DELIVERY.md)。
- 独立早期210行限定规则输出（含manifest计数行）和15项限定自然事务审计仍属于原8412文件候选；raw runner全物品断言失败与探索77011+1说明保留，旧UI/HUD/Shader失败不因新制作成功自动转签。最终功能/UI过程/代码规范三签及最终A+B共存回归待R。
