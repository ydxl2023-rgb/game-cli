# 地区、等级、发现及配置机制

2026-12-10，MW-066 开发分工记录；不是独立验收或完整交付签字。本文涉及的原文件、配置与当前目标哈希由 `regions-source-hashes.json` 记录。实际产品行为、资源安装及最终候选以主集成和独立 R 证据为准。

## 写前实际核对

已读根及产品 AGENTS、产品技能、完整探索计划、共享 development-rules、AUTHOR-STYLE、development README/CONFIGURATION/SYSTEMS/FRAMEWORK、Oathx 索引及 Entity/Core/Widget/Widget Extension/Actor/Battle/Explore 开发技能和模板保真规则。运行 `python skills/oathx/references/development/index_sources.py` 返回 stale（559 个索引文件，196 个变化）；未刷新全局哈希，不声称全库源码逐行审阅。

本分工实际读取的原方法包括 `LevelProxy.AfterRequestData/OnAdventureInitNotice/OnAdventureAreaUpdateNotice/OnAdventureStageUpdateNotice/RequestAdventureInit/RequestAdventureSelectArea/IsAreaUnlocked/RequestAdventureRandomEventLevelUp/OnAdventureRandomEventCreateNotice/RemoveNotice`、`HeroData.SetAreaID`、`PlayerProxy.IsMeetCondition`、完整 `UIExploreBigMapAreaCom`、`UIExploreBigMapView`、`UIExploreUpgradeLevelView/TipsView`、`UIExploreMapView.CreateRandomBossCom`，以及原 `ExploreSystem` 的 Moving/Execute/Leave、通知处理、NewHero/RemoveHero/Dispose。原地区20行、stage4行、等级193行（含80→91等真实间断）、事件80行、发现223行及所引用怪物40001～40020、20个 AttackPlay 的字段和完整分支用于本次配置准备。

目标实际核对 `ExploreEntity.Level/RandomEvent/Dispatch`、`ExploreSave/ExploreDispatchSave`、`HomeVillageEntity.Snapshot/Commit`、`BuildingEntity.GetUpgradeRequirement`、`BattleEntryEntity.SelectRandom/Gather`、`BattleSystem.OnRandomEvent`、`UIBattleEntry.InvalidateRandomEvents`、`BattleRandomMapCellView.Show`、`UIExploreLevel/Tips`、`FightResolver.CreateEnemy/CompleteCombatant`、当前生成 Config 类型及实体包接口。快照仍由村庄序列化复制，Commit 是唯一持久边界；规则分部只修改 detached 候选，不建立平行存档或 UI 状态。

## 来源到实现与验收对应

| 原方法与原配置 | 输入、状态所有者及提交点 | 目标与本次差异 | 必需验收 |
| --- | --- | --- | --- |
| LevelProxy 初始化、AreaUpdate、IsAreaUnlocked；tbbattlearea20行、tbbattlestage4行 | 原服务端下发 unlock/allArea/view/stage/current，MapId 查询 allArea，选择不是解锁 | ExploreSave 唯一 unlockedAreas/currentAreaId/viewedAreas；Area 分部只按原通关和天数门槛扩展解锁。Building 实际消费该集合由主集成 | 双门槛分别失败、北京时间零点、旧档起点、选中不能伪造解锁、11级服务与61428方向 |
| PlayerProxy.IsMeetCondition；PassedBoss8、ServerDay13 | 原通过集合与服务器天数为两个独立输入 | 已批准本地创建首日1、北京时间00:00递增；createdDayTicks 为该日午夜的 UTC ticks，缺失只初始化一次。复用现号角 ResetUtcOffsetHours=8 | 23:59:59/00:00、重启不重置、缺起点旧档、真实通关集合 |
| BigMapView.GetVisibleStages/AreaCom.SetData | 解锁stage加当前stage，再追加最高stage的下一组；已通需本区全部Boss | ReadStages/ReadAreas 独立投影 visible/unlocked/current/passed/viewed；保原4组每组5区和完整Boss列表，不用章节数字推断通关 | 原组可见/下一锁组、全部Boss与仅末关边界、焦点/云/拖动由UI独立验 |
| RequestAdventureSelectArea ACK、HeroData.SetAreaID；tbtask61428 条件131 param1=2 | ACK设当前stage/area，循环所有Hero.SetAreaID；SetAreaID只赋值，不清地图实例。原探索未订阅SelectedExploreMap | TrySelectArea仅接受已解锁地区，Applied计 areaSelections 一次；实际在途迁移由主沿真实召回/返回再派遣，原区冻结事件及已提交收据保留 | 区1/2往返、重复/锁定不计数、原区实例不重抽/误领、真实世界迁移 |
| RequestAdventureInit ACK viewArea.Add | 实际地图初始化成功后记已看，选区ACK不记录 | MarkAreaViewed 仅接受当前已解锁地区，主桥接在真正资源加载/页面初始化成功后Commit | 加载失败不记view、首次区1成功记view、重复不累计 |
| 升级View/Request/Tips；193级 UpgradeNeed/Weight/Reward | 当前成本和下一行实际Reward；原ACK返回current/next与dropList | 保当前 UpgradeLevel 事务，解除只允许ID1限制；NextID按AreaId+Level关联，不按全局ID+1；当前地区、唯一解锁和原EventLevel任务60756资格复核 | 1→2→3、另一地区、80→91、满级、不足、陈旧重复、跨区隔离、下一行奖励实际到账 |
| 原CreateRandomBossCom及Create/Remove Notice；223随机定义 | eventId为实例，defId为定义，area/坐标/status分别保存；原客户端不含服务端抽选算法 | 沿已批准实际事件完成时一次发现；权重按当前区实际行总和抽选，不因消费者缺失重归一。全部223定义可选；每区最多一个未处理实例，discoveryLevelId记原行 | 地区2 level2紫5%、1000/100/非整千总权重、已有实例不重抽、跨区各自事件与收据 |
| 原Boss消费者；当前仅普通201001/绿色201002已交付 | 原源码可以打开原BattleId，但产品后继完整战斗/搜索尚未交付 | ConsumerAvailable仅def1/2；ReadRandomEventConsumer 明确Available/Unsupported/Invalid，其他原品质/图标继续保留，不冒用绿资源、不伪造可打/已领奖 | 原品质0..4实际图、Unsupported反馈、仅既有消费者可操作，后继边界独立记录 |
| tbadventureevent80行、tbglobal执行时间、地区RewardPreview及tbitem | Hunting/Mining/Fishing/HerbPicking枚举1/2/3/4；执行3000/2499/7267/1599ms | 原ID/区/权重/时长完整导入；采集每次按本区真实材料×1为已批准本地规则；不把tbadventureyield111/166/218当单次产量 | 四类原时长、6～20复用第6材料档、无额外币/经验/稀材；真实提交由主验 |
| tbmonster40001..40020及AttackPlay20行 | 所有怪物Skill/DropItem为空、Gold/Fame/Exp为0；原属性Min=Max | 原实际攻击/HP/Armor、ID、列/等级、攻击播放/命中/弹道纳现FightModel/FightPlay；HuntingRuleID引用现获批v3的101004，主边界冻结规则 | 原怪物身份/非100HP/实际伤害、无伪造奖励、同报单位/动画及单次提交，主与R独立实跑 |

原 `RemoveHero(isBreakExplore)` 仍先 `SettleDelayModify` 再 Return/HeroComeback/Notify/重新派遣；原选择代码本身不足以证明服务端对已接受结果的取消策略。本地召回/取消与保存边界由主明确记录，不能称为已恢复原服务器实现。原 tbbattlearea.ExploreProgress 无已查活动消费者，不新增通关领奖。

## 正式配置准备与导出

`configuration/prepare_regions.py` 默认仅输出 Library proposal；主独占配置队列 `--apply` 才逐项调用现 UnityCLI 的 dry-run/apply。193级、80事件、223发现、20怪物/20攻击播放、20地区/4stage均从本机原 JSON 生成，数字ID保持。新工作表只有三行 e2cs schema 与首主键槽由工作簿工具建立，这是既有 CLI 不支持建表头的已核缺口；业务值仍正式 CLI 写。脚本不启动 Editor、不导表、不手写生成代码/meta/YAML。实际应用及正式导出由主保原始CLI记录。

`prepare_catalog.py` 补原地区预览、193级成本/奖励所需 HomeBuildingItem，既有行只补缺失原Tier，新行按原Name/Desc/Icon/Quality；不增加商店商品。HomeBuildingItem已有Tier是等级预览的实际消费者，不按物品ID或shopGoods猜档。新图标路径为共享 Common/Icons，原生导入由world提供。

`prepare_graveyard.py` 负责60005显式死亡子依赖配置（主另派专职实现）。已实际读原 GraveyardProxy 全部队列/失败/恢复/Dispose/OnDeploy、BuildingHeroAI.SelectAction、GotoRebirth/Rebirth和原升级UI；原60005/feature1041/10级均保原费用/条件/空ModelPath。原普通 SelectAction.MoveSpeedTimes=1；集结3/3.5不是原普通恢复倍率，Group特例不替换成部署槽。普通10秒免费满实际HP、81玩家金币加速为用户明确批准方案，不能称原服公式。HomeGraveyardSetting与新Function10013只由主串行应用；死亡业务/UI/真实路点/独立验收归专职与主集成。

三脚本每次apply均按当前 CommonText 最大NumID增量分配，保现别名及翻译源；因此需按主配置队列串行执行并重建计划，不把早期proposal的NumID直接并发写回。正式导出仍用 `tools/town/export-scene-config.ps1` 的既有 e2cs/语言保留链。

导出脚本新增安装 ExploreArea/ExploreStage/HomeGraveyardSetting，并调用本轮 `configuration/verify_export.py --skip-resource-files`：早期仅证明原数据/源Excel/正式导出的逐字段关系，不能证明新资产安装。最终须不带skip再执行并留报告。旧dispatch/growth/hospital-ui范围断言已按本次明确新集合增量修订，未变号角、绿副本、两恢复系统、历史任务及原资源检查保留；旧历史manifest原件不改。

## 开发检查与剩余验证

开发已实际运行三个proposal准备脚本（未自行应用Excel），原193行/20区/80事件与20怪物及20攻击播放已读取。首轮工具错误为tbitem主键实际为Id而非ID，修正脚本后成功；保留Library/命令输出，不把工具修正计作产品通过。

主集成首轮正式导出在安装生成物前被 CommonText 重复 NumID 拦截：配置准备helper误用只读stream，被旧工作簿dimension截断，遗漏后续原文案并分配了冲突ID。这是本分工可避免的工具错误，原失败保留 `formal-export01.txt`。helper已改普通typed读取；主用本轮 `before-regions-source` 完整原表保留全部旧别名/NumID/值，只重排本轮新增别名及引用。新验证器增加完整CommonText别名/NumID唯一、源/导出一致及旧保护逐行保留检查。不能把这次修工具计作功能或语言验收通过。

第二轮正式导出在安装前由旧医院完整校验阻止：共用HomeBuildingLevel追加两个复活字段，医院旧expected整字典未含新字段。校验仅精确追加医院全200级ReviveSeconds=0/ReviveHealthPercent=0，旧列和值均保留。对该轮正式output的 `hospital-schema-recheck01.json` 已数据/现有医院资源通过。新探索校验首轮误以1e-6绝对精度比对原Excel单精度路点与JSON短文本，ExitX原-41.97000122070312与-41.97是同一C# single；改为float32位值比较后 `explore-source-recheck02.json` 完整源保真通过，原工具无效失败保留。该报告CommonText877条、NumID/alias唯一、773旧行逐值保持；194新旧必需资源引用仍显式未核，不是资源安装或运行通过。

本分工未操作共享Unity导入、编译或Play，不提供功能/UI/规范独立签字。主需在同一最终候选实跑所有地区/等级/发现/迁移及合法核心循环；R按完整计划第6节独立核验。区域2原需101012，而现固定自然内容到101004，高区声明前置与合法核心链必须分开；不因源配置完整就声称自然20区或14章通过。

## early02 后的已交付英雄池补全

early02 实跑结束并恢复后，主明确解除冻结，授权补当前新手六人加138的七位配置池。重新读取原 `BuildingHeroAI.SelectAction`、`BuildingHeroStateExplore.Check/Enter/Break`、`ExploreSystem.AddTownHeroes/DispatchHero/RemoveHero`、目标 `ExploreEntity.NeedsDispatchUpdate/AdvanceDispatches/Eligible/InitialPower/AvailablePower`、`HomeScene.CreateActorDefinitions`、`HomeRecruitRuntime.Tick`、RecruitHero实际源行及当前原生Home场景绑定。

原town池来自Deployed，原同时最多6，原派遣英雄先真实走Transfer/ExplorePoint后才NewHero。目标沿已有“配置池内实际已拥有、HP>80%、服务/税/预约仲裁”的本地政策补消费者，不把战斗部署槽当原临时Group，也不新建AI。新增正式源行由 `configuration/prepare_roster.py` 准备，主独占CLI apply/export：

| 原英雄ID | 已有Actor实例 | 原结束坐标（现RecruitHero.EndXYZ） | 已有原模型与Skeleton GUID |
| --- | --- | --- | --- |
| 139 | 10 | -23.71, 35.3, 4.940002 | hero_20039，69e81b8fd665e0f42b0a502b8d8a1c8b |
| 127 | 9 | -29.46, 35.3, 4.01 | hero_20027，f3fe6f6ec9a00e1458e14431ac7c1ede |
| 143 | 11 | -27.9899979, 35.3, 9.320002 | hero_20043，8f57fb8713e7e774583860a80d4b0c5a |

三人的世界ActorShape→SkeletonAnimation→Skeleton.asset均在当前Home.unity已有序列化引用，与RecruitHero.SkeletonPath实际meta一致；不新增或复制世界模型。表内ReturnXYZ沿既有schema保原Recruit结束点，不以它替换当前世界返程的原GetTransferPosition。未拥有者仍被Eligible拒绝，不因有配置行发英雄、钱包或恢复低行动力。

七位是配置池，实际并发上限仍6个旅程所有者（所有phase!=Home，含离村/回城/召回和暂停阶段），本次不改上限或仲裁。NeedsDispatchUpdate新增与AdvanceDispatches相同的容量判断，位置在暂停/恢复和所有已到期事件检查之后、扫描新出发者之前。这样满员仅第七人符合新出发资格时不再触发每0.1秒整档clone，同时不屏蔽已到期执行/返程或暂停恢复。没有修改InitialPower/AvailablePower、stamina、staminaCapacity或任何旧记录。

必需差异复验：六人实际占用且第七等待；释放一个真实空位后第七经原世界出口派遣；满员时到期事件仍结算；暂停恢复仍推进；主energyPercent与非主旧0/2行动力重启不补满；新增三位真实狩猎、本人服务与收据身份。静态配置准备/源码差异证明不能替代这些Unity实跑。

## 原通关条件文案增量

另按主实际发现的UI来源缺口，重新读取原 `PlayerProxy.GetConditionDesc` 的PassedBoss分支、`UIUtils.Language`，以及地区2～20实际引用的19个 `tbbattle` 的SceneName/BattleName与原tblanguage。原条件文本是 `Language(SceneName)+Language(BattleName)+通关`，例如101012为“霍尔山12.山顶集结地通关”；原UI再追加“解锁”，不展示裸101012。

`configuration/prepare_area_conditions.py` 只准备19条稳定CommonText和20行ExploreArea.RequiredBossTextIDs（首区为空），按同一RequiredBossIDs原顺序平行引用，不安装对应固定战斗、开放关卡或改奖励。新增快照requiredBattleTextId与requiredBattleId使用同一FirstUnmet索引，已满足全部条件时两者均0。独立源校验逐区核平行长度及19条实际原文本，正式文案/字段仍由主统一CLI apply/export。世界UI负责消费此TextID，不能再套旧“通关{0}后解锁”造成双重“通关”；完整提示格式由同轮语言表维护。
