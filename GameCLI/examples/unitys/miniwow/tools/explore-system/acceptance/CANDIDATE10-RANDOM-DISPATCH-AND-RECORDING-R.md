# Candidate10 独立退回：D08 新派遣重复首轮随机响应

候选8081项 SHA `93f6fc04031a55a7f59f643c7c62de3112c8f7b33c0ff8453ba4b1294adccc77`。实际运行 `20261210-164248-party-explore-early`，不是脱离世界矩阵。

## D08（P2，产品）

`ExploreEntity.AdvanceDispatches`（`ExploreEntity.Dispatch.cs`）只在首次创建hero时生成seed，每次真正接受新的dispatchId却将sequence重置0。`BeginMapMove`使用`new Random(seed + sequence++)`，因此同地区下一趟必然重放前一趟的事件定义与路径。正在途、重挂和读档保持冻结结果合理；本缺陷发生在新的自然派遣。

实际143的两次完整不同派遣`b8c7dfd303464ee884c7f4f5937b077d`与`ec6989cbc7764abd83857e4b8ae6159b`，同seed−2142415187、步骤1..5均为8/6/8/6/8，保存的起点/控制点/终点逐值重复；多个125新派遣同seed−266363216，均7/5后自然死亡。证据`preparation/candidate10-natural-new-dispatch-random-sequence-audit-r01.json`保存全部实际组。未搜索或修改seed。

原服务每次到达消费新响应/NextEventData，原Moving创建新随机路径；开发方已独立重读完整请求/响应/四事件/Moving分支确认。退开发仅在真正接受新dispatchId的现有事务产生新的自然seed，不改变当前在途seed、报告、HP、权重、价格或已付期限。修后须实际不同派遣/恢复保冻结复验，不能仅以seed差异签完整随机分布。

## 有效业务范围及未执行

主125已四次实际40002狩猎提交1300→0；圣所免费10秒到期恢复1300并本人再次派遣。143始终没有本轮Hunt，食物20份真实制作后被全村消费完，143真实Home/行动力0、Inn等待缺食物。未执行非主死亡、81加速，不能签整个P2。自然127/133实际40002均获胜无净损伤，不能用此前一次固定receipt矩阵预测代替真实结果。

## T06（工具，无效世界录像段）

最后世界段结束时现有共享window recorder报`Video lost capture frames or changed their final presentation time.`，原failed段/原异常保留。该段不用于画面验收；此前007/069/081已闭合段另交独立scan→inspect。原`capture.json`使用既有`-t240`；实际约400秒后才stop，source5758帧而video5757，最后source PTS240.012658超过该上限，video末PTS239.964813，差0.047845秒。因此本次是时长上限截去末帧的工具失效，不归产品。后续普通长观察会在上限前60秒正常闭段/重开并明确UI间隙，连续resize段不切分；不改共享工具/上限/完整性门禁。历史失效段仍保failed。finally已先恢复，自动postamble因录像异常未执行，R随后只读补齐全部审计，并窄修自有runner的finally嵌套，今后即使录像失败也执行最终审计、不吞原错误。

## 恢复与租约

`preparation/candidate10-after-R164248-restoration-independent-r01.json`核最新072733保护native7/typed3/双镜像逐值exact，canonical `f021ae3ab8c68df71f03b77b498327aaa8553fae93be0edb4ff921ad0a217928`。`...product-tools-and-status-independent-r01.json`核8081产品0漂移、23实际已加载归档/磁盘0差、原最后status Stopped/unpaused/无transition、activeBackup false。已正式归还root租约集中修D08。
