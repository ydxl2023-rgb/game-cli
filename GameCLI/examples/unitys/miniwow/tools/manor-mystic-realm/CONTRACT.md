# MW-049 领地秘境协议及存档契约

核对日期为 2026-12-17。本文记录静态源码和正式配置。运行证据、独立结论与章节路线分别留档。领地战役、抢夺、助威均不接入。

## 证据和边界

* 原客户端根目录为 [HotUpdate](../../research/code-study/managed/decompiled/HotUpdate/)。[ManorProxy.cs](../../research/code-study/managed/decompiled/HotUpdate/Zombie/ManorProxy.cs) 第 71～272、1048～1084 行给出请求、应答和通知。[zfoocs](../../research/code-study/managed/decompiled/HotUpdate/zfoocs/) 的 MysticRealm*Request、Response、Meta 给出字段。原服未提供，客户端只能证明发包、消费、页面反馈及部分边界条件。
* 本地由 [ManorSystem.OnMysticRealm](../../client/Assets/Scripts/Systems/Manor/ManorSystem.MysticRealm.cs) 处理 ReqManorExplore 的 page、control、index、revision 和可选 teams、workerId、manorRevision。持久化归 [HomeVillageEntity](../../client/Assets/Scripts/Systems/Home/HomeVillageEntity.MysticRealm.cs)，结构见 [MysticRealmSave](../../client/Assets/Scripts/Systems/Manor/MysticRealmSave.cs)，配置覆盖见 [TABLES.md](TABLES.md)。
* UIManorMainView 的领地入口直接打开 Start，Start.OnClickEnterBtn 直达 SelectStage，OnClickBackBtn 按 runMeta.sweep 返回扫荡或地图。原 SelectMode 两个点击方法为空，未另设中间页。1074 要求 62701 已领，本地还检查领地已开且等级大于零。原 ShowPopup 为 false，入口无需等到 62810。

## 请求和响应矩阵

左列是原 ManorProxy 方法。协议列省略类型前缀 MysticRealm 及 Request、Response 后缀，括号内是入参，箭头右侧是返回字段。除 FormationInit 与单向 End，均有 code，经 UIUtils.CatchError 成功才回调或通知。通知默认带 ManorDungeon 前缀，括号注明全名的除外。本地以成功提交后的快照刷新对应页面，失败保留原状态，部分操作用 RejectMystic 提示。

|原方法|协议及字段|原通知或回调|本地操作和状态|
|---|---|---|---|
|RequestMysticRealmInfo|Info() → maxMainId, exploreTimes, runMeta, hasSweepRecord, sweepRescueCounts, sweepItems, sweepAp, sweepRecordExpireTime|Init|ReadMysticRealm 复制存档，投影今日次数、卷轴、徽记、领地等级。record 存在和是否到期分开判断。|
|RequestMysticRealmStart|Start(mainId, useItem) → runMeta|Start|StartMystic 创建普通局并生成所选难度第 1 层。已有 run 时拒绝，继续探索不扣费。|
|RequestMysticRealmMove|Move(cellIndex) → ap, beforeStatus, beforeNodeType, items, cellMeta|Move|ActMystic → MoveMystic。旧快照给出首次和原类型，提交后刷新地图，Main/arrived 核当前位置再调用 Arrive。|
|RequestMysticRealmChoice|Choice(cellIndex, choiceIndex) → ap, items, cellMeta|ChoiceEvent|位置取当前 curPos，仅接受状态 6 及有效零基分支，RevealMysticTile 消费已冻结结果。|
|RequestMysticRealmInitDeploy|FormationInit() → teamHeroIds|直接 callback|PrepareMysticHeroes 与 Deploy 读取最近确认的三队，过滤失效英雄。|
|RequestMysticRealmOneKeyDeploy|FormationOneKeySet() → teamHeroIds|直接 callback|Quick 按真实战力降序跨三队轮流填充，满员再按清空。未提交的编辑仅驻留页面。原服组队算法不可见。|
|RequestStartMysticRealmBattle|Battle(index, useItem, heroIds) → id, battleMeta, begin, ap, cell|BattleSettle|BeginMysticBattle 一次落档费用、队伍、battleIndex 与 pending 战报。attemptId 关联本地尝试，无服务端 begin 时钟。|
|MysticRealmBattleTeamFinish / QuitMysticRealmBattle|本地回调，无第二个结算请求|BattleFinish / BattleQuit|PlayMysticLanes 等全部结束，或跳过后进入 BattleEnd。关闭战果时 FinishMysticBattle 认领已冻结结果。|
|GetMysticRealmTimeScale / SetMysticRealmTimeScale|原 ZPlayerPrefs.MysticRealmBattleTimeScale|BattleTimeScale|ToggleMysticSpeed 在有 pending 时提交档内 speedup，ChangeMysticSpeed 调整当前播放。|
|WorkerRecruitRequest|WorkerRecruit(index) → cell|ManorRecruitWorker（全名）|RecruitMystic 转入正式领地，按当前格或扫荡列表索引操作，人口不足进入遣散流程。|
|RequestMysticRealmTempBackpack|TempBackpack() → items, rescueNum, recruitIds, costAp, mainId, level|RefreshManorDungeonBackpack（全名）|Backpack 读 run.items、rescues.Count、recruitIds、costAp、mainId、level。查看不发奖。|
|RequestMysticRealmNextLevel|NextLevel() → finish, runMeta, settleItems, settleRescueCounts|EnterNextLevel|普通出口 ActMystic.NextLevel 或守卫胜利后 AdvanceMystic。最高层、后继场景或最终结算一次提交。|
|RequestMysticRealmSettle|Settle() → items, rescueNum, recruitIds, costAp, mainId, level|Settle|Exit 或 Exhausted 确认后 SettleMystic 入账，保留 settled 局供 Overview 查看。|
|RequestMysticRealmSaveRecord|SaveRecord() → code|SaveRecord|已结算普通局覆盖旧记录并清 run。本地合并原成功通知后再发 End 的步骤。|
|RequestMysticRealmSweepStart|SweepStart(useItem) → runMeta, items|SweepStart|StartMystic 的 sweep 分支扣入口费用、拷贝记录、重抽候选、立即入账，SweepWorker 继续解救。|
|RequestMysticRealmEnd|End() 无应答|无|ActMystic.End 只清已结算普通局或扫荡局，保留既有记录和已得奖励。暂离不调用 End。|

RunMeta 的 mainId、level、ap、curPos、sweep、cells、settle 分别对应 MysticRun 同名字段及 settled。CellMeta.index 为列表下标，nodeType、status、nodeValue 留在 MysticCell。CellMeta.worker 中 WorkerMeta 的 workerId、talent、battleId 展开到格子，CellMeta.end 中 EndMeta 的 needAp、battleId 取出口的 nodeValue、battleId。布局、事件分支、明细物品与待播战报随档保存。

## 本地规则与用户确认

下列地图、过层、奖励、记录和扫荡费用口径依据本次用户确认。原界面仅发请求、接结果，不能据此复原服务器随机序列。原 tblanguage.MysticRealm_Info 的 12 难度、每步 1 点与当前表冲突，采用现表 100 难度、初始 300 AP、每步 3 AP。

### 入场与地图

* 两种入场共享每天 2 次免费额度，耗尽后 useItem 才代表卷轴 70069 一张。每天按 DailySetting.OffsetHours=8 的零点换日，保留当前局和记录截止时间。ReadMysticRealm 在副本刷新显示，下一笔成功操作才持久化。入口使用系统 UTC 毫秒，本地无可信服时。
* [GenerateMysticFloor / MysticTile](../../client/Assets/Scripts/Systems/Home/HomeVillageEntity.MysticMap.cs) 按 Scene.Type 取固定引用或按 Weights 抽一个 LayoutIds，再用 FixLayout.Node 生成 25 格。现表没有独立 Random 场景，RandomLayout 不按同号覆盖模板。每项使用实际权重总和，整层连同隐藏分支一次生成并提交，重进不再抽。
* 原 UIManorDungeonMainView.GetGridByCoord 和 CheckValidMovableGrid 对应下标 y×5+x、四邻一步。初始定位 Begin。每次合法进入目标格含回头均扣费并将该格预抽的 70062 储备经验放入临时背包。经验可重复，首次事件只触发一次。AP 不足、越界、跨行跳格和待选择时拒绝移动。
* MysticRealmNodeType 依次为 0 空地、1 起点、2 出口、3 随机、4 选择、5 宝箱、6 陷阱、7 泉水、8 佣兵。随机按 Resource.NodeIds 和 Weights，选择题从 300 行等概率取题，三个结果按原序。宝箱按 ItemWeights 抽一项固定数量，陷阱和泉水按闭区间均匀抽，陷阱最低到零，泉水代码未封顶。
* MysticRealmCellStatus 依次为 1 未探索、2 已探索、3 待解救、4 可招募、5 已招募、6 待选择、7 守卫。回到 3、4、7 时可继续交互。原 MainView 对出口检查移动后 AP 大于零，本地 Arrive 同步该条件，恰好耗尽走结算确认。

### 编队、费用与工人

* [BeginMysticBattle](../../client/Assets/Scripts/Systems/Home/HomeVillageEntity.MysticBattle.cs) 校验实际持有、存活、BattleReady、三队各 1～5 名且全局无重复。原 DeployView.OnClickBattleBtn 使用 0～2 队号，空位不发，SortHero 按 Column 排序。原 BattleEndView.OnShow 任一队失败即整体失败，当前战斗表取 WinsNeeded=3。RecommendPower 用于提示。
* BlacksmithEntity.CaptureAttributes 读取实际等级、星级、技能、穿戴、词缀、已装圣印及雕像部位、领地祝福等，FightRuleSnapshot 复制输入并冻结技能，FightResolver.Resolve 产出三路战报。原 ManorDungeonBattleController.PreLoad 与 GameMode 的多路播放在本地由 StartMysticPlayback、BattleLaneView 和独立临时场景执行，按 displayOrder 排列，1 或 1.5 倍，StopMysticPlayback 关闭房间、解绑画面、清指示器并请求卸载场景。
* 战斗 useItem 表示改用救赎徽记 70063 支付解救费，数量取 MysticRealmWorker.Ap。守卫只扣 Scene.BattleNeedPower，现表为 10。支付与战报同笔提交，失败不退款且目标仍在。普通解救获胜追加来源 sceneId，招募成功才写正式工人、增加领地 revision 和 run.recruitIds。未招募不占用队列。
* 工人从对应 Resource.WorkerIds 按 WorkerWeights 抽取。WorkerPreview 表用于展示。天赋在原工人闭区间取整数，按当前领地 TalentLimit 放大并向下取整。人口使用 PersonNum 累加。[DismissMysticWorker](../../client/Assets/Scripts/Systems/Home/HomeVillageEntity.MysticWorkers.cs) 仅在待招募且人口不足时按两个版本号和实例 ID 确认遣散。在途工人撤出后重算剩余队伍，空队保留已走距离，已到时拒绝。返还品质 BreakAmount 与既有训练成本。遣散和最终招募是分开的确认。

### 过层、结算及扫荡费用修订

* 第 1 难度首层 BattleId=0，到出口且 NextLevel 成功才写 completed[1]。有守卫时仅胜利认领后推进。第 10 层从 BattleId=2000004 起，胜利进入下一难度第 1 层，保留本局 AP 和背包。难度 100 第 10 层无后继时自动结算。ManorProgressFor 用 Param1 读取难度最高已完成层数，允许提前达成。扫荡、打开页面、普通移动、解救胜利、提前结束均不补过层。62810 的手领奖励另走任务收据，见 [CHAPTER.md](CHAPTER.md)。
* 临时 items 仅在 SettleMystic 发布到村庄库存。提前确认结束和最终通关均可查看结算。已入账的普通局只允许保留记录或结束。扫荡则在付费开始时立即入账，关闭结果页面不再发放。记录有效期从手动保存算 604800 秒，截止毫秒等于当前时间即失效。允许重复使用，每次都需入口费用。覆盖替换整条旧记录。每个成功解救来源场景各重抽一次，不复制已招募实例，不自动判胜。
* **费用按用户最后确认的“仅记录成功解救实际消耗的行动力”执行。** 原 tblanguage.SweepRecords_Info 明示解救失败消耗不累计，且一次扫荡只可使用一次徽记。run.costAp 累加移动和 AP 支付的战斗支出，陷阱与泉水直接改变余额。解救实际扣 AP 时把本次费用暂存在 pendingRescueAp。FinishMysticBattle 仅在胜利时转入 rescueAp，随后清空暂存。失败、移动、陷阱、守卫、徽记支付均不增加可保存 AP。徽记胜利仍增加成功解救数量。SaveRecord 取 rescueAp 写 record.ap，扫荡以该额度开始。扫荡支付徽记时即置 badgeUsed，失败和重进都不重置，WorkerEvent 关闭对应徽记选项，同一局第二次支付在业务层拒绝。
* **记录的物品范围只含材料和储备经验。** 对正式 MysticRealmResource 的 1000 行 ItemIds 和 EmptyItemId 去重得 29 种。与 ManorGlobal.WokerExpItem、WoodItems、AuraTotalResources 取交集命中 22 种，即 70062、83031～83033、83038～83049、83056～83058、83116～83118。排除 70063 救赎徽记、70065 商队指南和五种 ItemCard（83023～83026、83028）。七种道具仍可通过原局普通结算入账。复核时应分别比较普通总览、SweepRecord 新记录预览、保存的 record.items 及扫荡所得，避免把原局可获得的特殊道具重复发放。新记录预览使用 rescueAp，背包保留 costAp。已复查 MysticRealmSave.ReplayItems 在新旧记录预览、保存及扫荡入账四处统一过滤。
* 原 SweepRecordView.OnClickCoverBtn 弹出覆盖确认，本地先显示 ConfirmSave，取消只返回记录比较页。原 SweepWorkerView.OnClickExitBtn 暂离，OnClickEndBtn 才发 End。本地首次退出扫荡列表可先显示 SweepResult，关闭结果后按原选择保留或结束，暂离后不重复计算收入。
* 核对算例为移动花 6、失败解救花 10、成功解救花 20、另一次成功用徽记、守卫花 10。应记录两个解救来源和 20 AP，普通 AP 总支出为 46。该算例仅说明规则，未充当实际验收。

## 事务和复核边界

ChangeMystic 校验开放条件、revision 和时间，ActivityCandidate 取独立候选，成功后版本加一并 Commit。pending 存在时普通操作和新开战拒绝。战果校验 attemptId、模式、战斗 ID 与格状态。ContinueExploration 恢复待播战报、已结算总览、扫荡列表或地图，恢复战报从头播放，沿用原计算结果。UI 动画回调不直接发钱。旧档缺少 mysticRealm 时使用字段初始值，默认最高开放难度 1。跨日、异常中断、写盘失败和旧档迁移的动态表现须结合实际回读判断。

服务器独有的一键排序、天赋随机、支付时序及记录保留方式采用上述本地实现，不能推断随机种子、网络延迟、绝对时间防篡改或历史服端掉率。页面差异见 [UI.md](UI.md)。本矩阵不代替逐项运行证据。
