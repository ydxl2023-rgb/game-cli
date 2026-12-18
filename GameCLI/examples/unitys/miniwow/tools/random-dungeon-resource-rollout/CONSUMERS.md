# 随机副本消费者与后续接口

## 入口到领取

原 LevelProxy.RequestAdventureInit 从响应重建实例字典，OnAdventureRandomEventCreateNotice 增补实例，RequestAdventureRandomEventReceive 携带区域与实例 ID 并在成功回包时显示物品。原服务端抽取细节没有由此给出。本地沿用 [MW-072](../random-dungeon-system/DELIVERY.md) 的规则，以下均为代码与配置对应，实际操作结果另见验收记录。

1. ExploreEntity.DiscoverRandomEvent 在地区已开放、任务收据及容量允许时调用 DrawEvent。先按当前 ExploreLevel.QualityWeights 选品质，再在相同地区、品质且任务资格成立的定义中等概率选择，最后选空余坐标。实例 eventId 与 defId 分离，保存 discoveryLevelId、过期时间和坐标。搜索由 BattleSystem.OnSearch 校验当前页面与地区，HomeVillageEntity.SearchRandomEvents 仅在 Applied 提交。搜索票 83009 与集结号角 83008 分账。
2. BattleSystem.OnRandomEvent 检查现地区与 ExploreEntity.ReadRandomEventConsumer。后者要求定义地区正确、ConsumerAvailable、BattleEntry.Mode 为 1 且地区相同。Reward 状态走手动领取，Assembled 状态由 ResumeRandomAssembly 恢复保存的报告和 FightRuntime，其余走 BattleEntryEntity.SelectRandom、ShowRandomEntrance、OnRandomGather。允许发现与可开战是两道检查。
3. BattleEntryEntity 在部署后重读实例、有效期与战斗 ID，FightRuleSnapshot 固定战斗阵容和材料，FightResolver.Resolve 产生报告。HomeVillageEntity.RecordRandomAssembly 校验三路成员、实例和尝试 ID，首次成功才扣配置成本，在同次 Commit 保存税率、材料、队伍和 Assembled 状态。更新相同尝试保留原税率与材料。CancelRandomAssembly 释放实例，不返还已付号角。
4. FightMaterialDrops.Freeze 使用正权重材料预览生成精英和通关候选，Assign 按胜路击杀与槽位分配。HomeVillageEntity.SettleRandomFight 验证未入账的 attemptId 和当前已付实例，调用 TaxEntity.AccrueBattleIncome 与 BattleSettlementEntity.CompleteRandom，记录收据、最后报告及胜次。胜利转 Reward，失败转 Available。ClaimRandomEvent 只接受 Reward，按 RewardItemIDs 和 RewardAmounts 加入普通奖励，并同次写入 Claimed。不能从普通奖励推断材料实得。
5. BattleSystem.ReportSearchProgress 按地区汇总 victories，以 param2=0 上报全部品质，再按非零品质分组。TaskSystem.OnProgress 面向实际任务集合。保持 MW-077 来源地图、76043、1000017 与 MW-051 材料供给入口不变，本表不证明自然经济足量。

## 第 41～114 章

地区 6 需检查 105030、开服日 3、任务 60432 和当前探索等级。ExploreLevel 的 53、54、55 是 ID，对应本地区等级 3、4、5。两次升级各需 83101 × 1，升级任务条件 60756。品质权重依次为 50/45/0/5/0、0/93/0/5/2、0/36/50/10/4。两战均使用 map_30，每次首次集结扣 83008 × 1。

|事件|战斗|首次正权重|普通奖励|DropID / 抽数|
|---|---|---|---|---|
|27|206005|54 时品质 4 权重 2|70008 × 40、76011 × 20、77002 × 20、77012 × 20|1054 / 2|
|25|206003|55 时品质 2 权重 50|70008 × 60、70001 × 2000|1053 / 2|

地区 20 的 14 个候选为 220001～220005、320001～320004、420001～420003、520001～520002。原 tbtask[64221] 条件 112 AssembleAreaQualityRandomBoss，参数 20、0，目标 3。地区配置前置 119050 和开服日 60。候选逐项装配见 [events.csv](events.csv)。未提前派发此任务，历史累计或任务激活后计数的最终口径留给正式章节联验。无论资源覆盖怎样，当前第 40 章与固定战 106016 边界均不由此工单扩展。

## 已有材料与功能门槛

原 tbfeatureunlock 的 RandomRally 1014 对应 60432，EventRefresh 1029 对应 62101。ExploreEntity.SearchEvents 同时要求两笔任务收据、当前开放地区、无重复请求及无已集结实例。tbglobal.AdventureEventRefreshNeedItem 为 83009 × 1，原刷新时点 0、8、10、12、14、16、18、20、22 时，容量 3，持续 54000 秒。tbglobal.AdventureRandomEventStamina 则为 83008，上限 20，每 3600 秒恢复 1，本地购买成本 70008 × 100，日限 10。

原 tbitem[76043].Jump 和 BlacksmithMaterial[76043].JumpIDs 均指向 1000017，TaskGuide 的动作是 OpenUI("ExploreMapPage")。材料 76043 在本批候选中仅见事件 13，地区 4，战斗 204001，材料权重 2892。跳转到地图不会指定搜索命中或保证材料掉落。[既有跳转专项](../equipment-system/STATUS.md) 与 [打造来源证据](../forge-task-verification/TRANSACTIONS.md) 保留各自覆盖范围。
