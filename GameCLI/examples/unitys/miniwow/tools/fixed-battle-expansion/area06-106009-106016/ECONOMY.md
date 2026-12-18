# 地区 6 固定战首通与消费

## 首通应收

按研究表 tbbattle.Reward 原顺序写入 FightRule.RewardItemIDs 与 RewardAmounts，名称来自 tbitem。下表只统计固定关首次胜利的配置应收，不计挂机、任务、测试补给、升级开销或奖励。实际入账、重启与重复结算观察见 [验收记录](ACCEPTANCE.md)，缺少运行证据的行不能据此认定到账。

|关卡|70047 圣印秘钥|83101 灰烬之证|70008 永恒晶钻|
|---|---:|---:|---:|
|106009|2|0|100|
|106010|2|0|100|
|106011|2|0|100|
|106012|2|1|100|
|106013|2|0|100|
|106014|2|0|100|
|106015|2|0|100|
|106016|2|1|100|
|合计|16|2|800|

106012 与 106016 的 DropTips 为 83101，供入口的 SpecialIcon 使用。三个奖励均从 Reward 数组读取。前两项兼容列无法表达第三项 70008。沿用本地 v4 规则的 RegularRewardPolicy=0，原 BattleDrop 没有作为额外固定首通收入。未推断原服抽取或概率。

## 交易边界

- FightResolver 创建固定战报时冻结全部奖励。BattleSystem.OnFinished 检查实例和战报后调用 HomeVillageEntity.SettleFight。重复 attemptId 由 HasFightReceipt 拒绝。新场次只有胜利且 passedStages 尚无此关时才发首通奖励，失败不加通关记录。
- SettleFight 在同一份 Snapshot 写入收据、lastFight、grantedRewards、物品与 passedStages，再调用 BattleSettlementEntity.CompleteFixed 和 Commit。BattleSystem 在提交后报告 ReportPassed，再进入 PresentSettlement。关闭弹窗不承担入账。中断测试应在提交前后分别读回，并按同一 attemptId 对账。
- BattleEntryEntity.Check 检查 60101、英雄和前一个固定关的实际通关记录。它本身没有禁止当前已过关重选。UIBattleEntry.InvalidateStages 以地区 BossIDs 和已接入 BattleEntry 生成通关、锁定和最新状态。是否可通过实际按钮重新开战以验收操作为准。
- HomeReady、TaskChanged 触发 ReportProgress 重报历史通关。tbchaptertask 第 41 章的 63826 与 63829 观察 106012 与 106016。此次入口 TutorialTaskID 为 0，保留后续单独派发边界。

## 消费验证条件

- HomeSettlement 17 的 RequiredBossID 为 106010，RequiredTaskID 为 0。16 级村庄在 HomeVillageEntity.CanUpgradeSettlement 直接读取 passedStages，UpgradeSettlement 再检查显示等级和余额，消耗 70001 × 90000。只读通关条件与真实升级应分别取证。
- ExploreSystem.Level → HomeVillageEntity.UpgradeExploreLevel → ExploreEntity.UpgradeLevel 读取当前区域、开放记录、60756 收据、当前行 ID 和 AllowUpgrade，使用 next.items 中的库存。地区 6 探索 3 → 4 级对应 53 → 54，4 → 5 级对应 54 → 55。每次消耗 83101 × 1，并按目标行发 70008 × 50。首通后直接核对应收，若再升级须单列支出与目标行奖励。
- 106012 可提供 3 → 4 的一份材料，106016 可提供 4 → 5 的一份材料。升至 4 级后随机品质 4 权重为 2，升至 5 级后品质 2 也有权重。206005 和 206003 的随机资源与消费者属于后续独立范围。本批没有开放它们。

## 独立复算的实际到账

同一辅助历史副本从 106008 接续，本批补给、测试英雄和手写存档增量均为零。R2 的 00001 至 00029 三项道具从 174、20030、0 到 190、20830、2，实得 16、800、2。每场在结算页出现时已提交，关闭返回时三项余额和本场收据不再改变。每场精确数值见 [逐次结果](results.csv) 中 DFIX-R2 的 before/after，顺序是 70047、70008、83101。未合并 R1 或预检奖励。

独立 Mono 复核读取原检查点副本，调用当前正式程序集，不接 PlayerPrefs。106010 前后 CanUpgradeSettlement 从 false 变为 true，未购买升级。106011 后探索 53 因材料不足拒绝，106012 后 53→54 成功，83101 由 1 变 0、70008 由 20430 变 20480。106016 后另外读取新快照，连续 53→54→55，83101 从 2 到 1 到 0，70008 从 20830 到 20880 到 20930。以上是独立内存消费检查，未将升级写回实跑档。见 DFIX/review-consumers-R2.txt。历史检查点已含辅助养成，不能据此推断从零开局的自然经济。

R3 的 00005、00009 分别为重复挑战失败、重新部署后获胜。各有一条新场次收据，grantedRewards 为空，余额与通关集不变。返回后 00006、00010 再次核对。正式程序集另核拒绝重复提交，见 DFIX/review-consumers-R3.txt。
