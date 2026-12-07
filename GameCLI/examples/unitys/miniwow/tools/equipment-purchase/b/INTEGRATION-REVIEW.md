# M 柜台集成只读复核

2026-12-07；B没有修改正式文件/操作Unity。M并发修改期间复核，来源瞬间哈希在INTEGRATION-REVIEW-HASHES.json；后续候选须重新核对。此报告不是独立实跑验收。

## 服务优先级追加纠正

此前“恢复优先”及recovery!=Complete的泛称撤回：已Healing/dining才阻挡本批Tax/Buy；未付费Traveling对应低优先医院意图可暂停。原Healing状态还包含末段入服务移动，目标现有粒度未逐段还原，不能隐去限制。静态可达冲突及4文件隔离协调方案见 `service-priority/REPORT.md`，未改candidate03、待M新候选/R影响复验。

## 最新状态（第二次原方法复核）

M已修正历史三项：Recall每帧先清服务/待税冲突route并保留预约，Complete wrapper重查dining/recovery/pendingtax/dispatch；Returning不再提前置Home；Recall/Tick无orders早返回。B已静态查看这些分支存在，不能把它等同独立Play通过。M报告当前全项目171源代码检查exit0与architecture初检pass，B未独立重跑或扩大为运行验收。

**进一步纠正**：旧Returning仍走ReturnX/Y/Z(home)，不是原Transfer。我此前“保留Returning即可保持原Transfer”的建议不充分，已撤回。真实自然返程为ExploreComeback→GotoTransfer3，详见 `return-transfer/REPORT.md` 与隔离patch。故三项初始修正中前后两项已静态落地；Returning提前中断已修复，但其原Transfer终点另有此次新patch待M合入。

## 历史发现及修正建议（保留来源记录）

### P2：已有购买路线忽略后来开始的旅店休息

`HomeEquipmentPurchaseRuntime.Tick` 的primary recovery/dining校验仅在 `!routes.TryGetValue` 中（约98–106行）。一旦路线建立，旅店Rest能合法开始：`InnEntity.Execute(Rest)`（57–67行）只排除探索/治疗/已有休息，没有购物排除。之后runtime仍走柜台、推进arrivedSeconds并成交；而HomeOpeningScene.ShowVillage会因dining隐藏primary模型。可自然复现：加伦有个人钱且行动力不足→下单→到柜台前或到达0.5秒内开始Rest。于是英雄一边原旅店休息一边隐身购买，违反原作Rest3优先于BuyEquipment99、以及稍后前往语义。

最小修正：把未成交primary服务互斥检查移到每个order循环开头，覆盖已有路线；冲突时只Remove该order世界路线/泡泡并保留预约，继续原服务，服务完成后从实际位置重新走柜台并重置0.5秒到达等待。不能通过禁止原本合法Rest简化流程。已committed订单只清表现/等待，不回滚。`CompleteEquipmentPurchase`边界应按该实际预约hero就近拒绝仍dining/recovery不可购物的未成交请求，避免未来直接调用绕过。无需新增timer/generation。

### P2：购物打断已经开始的自然世界返程

`ExploreDispatchRules.RecallForPurchase`（约207–217行）把非IsTimed的Departing/Returning统一直接置Home。于是Returning英雄购物时，`HomeExploreDispatchRuntime`会退掉尚未到达的原返程路线，购买立即从途中开始；原作自然探索完成后 `BuildingHeroAI.ExploreComeback`安排GotoTransfer9，而BuyEquipment99不能打断该高优先级传送路线，必须先完成原传送路线。

此前建议（已补充纠正）：`RecallForPurchase`对Returning早返回false，购买通过dispatch非Home等待；但真正ArriveDispatch(Returning)只有在终点也修为原Transfer后，才证明传送步骤已完成。不能把旧ReturnX/Y/Z当原Transfer；新隔离方案见return-transfer/REPORT。Departing本来是Explore1010动作可被购物打断，可保留当前逻辑。实际地图Moving/Executing/LeavingMap中断后Recalling→原入口恢复→真实传送路线继续沿用。不要对Returning重Warp或增加另一返程计时。

### P2：无预约仍每帧新增复制全部探索/历史税记录

`HomeEquipmentPurchaseRuntime.Tick`在清理stale routes后，即便orders为空也执行 `CaptureDispatches()` 和 `CapturePendingTaxes()`（约94–95行）。前者JSON复制dispatch，后者 `CaptureTaxes()`先JSON复制全部历史税条目再过滤，税收据随重复副本增长；每帧多做一套不服务任何购买的分配。

最小修正：stale路线精确清理后加 `if (orders.Length == 0) return;`，再处理Fight暂停和dispatch/tax捕获。Recall函数的空数组循环本身很小，不需要新缓存。当前新增购买路线**没有每帧完整HomeVillage Snapshot**：RecallEquipmentBuyer先查实际state相位，只有真正第一次recall才全量Snapshot；before/after装备属性Snapshot和经济Snapshot仅成交时发生，不应为了消掉这些一次性读取建立第二权威数据。

## 已确认不再是缺陷

初读OnGather在entry.Gather前取消预约，空路/无效阵型也会释放购物。已观察M并发改为 `BattleEntryEntity.Gather` 在部署/每路/属性及randomEvent校验通过后、Resolve前取消实际参战英雄；该具体问题已消除，不能继续报告为残余。

## 通过静态核对的边界

- 个人余额：预约只ReadHeroGold，柜台CompletePurchase只SpendHeroGold(order.heroId,order.price)；价格冻结，重校验实际库存与职业，玩家Gold/税余额没有代付路径。所有账本和装备在Home候选Commit，随后同步MarkPurchaseCommitted；已有committed再调用被拒绝，完成等待释放不退款。
- 新B：CounterRoute保留purchaseId；Recall先精确清理已经不匹配订单的旧路线，再运行dispatch/tax/purchase；普通关页不清预约。取消A后同英雄新B不会让A按mutable UI选择成交；未看见新增generation或UI加载镜像。
- 税点：购买等待本人pending税和tax.HasRoute；Tax先Tick、购买后Tick；最后一条税当帧仍由tax.HasRoute阻挡，下一帧退税路线后再装柜台，避免旧税路线Stop新路线。
- 完整Return/重启：System.OnSessionClosing/OnDetive清transient orders，HomeRuntime.OnUnload先village.Release再context.Release/ReleaseActors；已committed经济保留，不自动扣第二次。持久Recalling没有预约时仍会由现有dispatch走完返回再Home，不会凭空成交。异常进程结束实际持久写完整性仍须R实跑，静态不能代替。
- Fight接管：实际参战预约在冻结前取消；下一Home Tick Recall先移除旧购买路线，后dispatch/tax处理Fight暂停。未参战预约暂停且不扣款；结束后从既有订单继续。需R观察世界actor与表现暂停是否符合原流程。

## 复验建议

R按原验收继续自然流程；新增只覆盖这次差异：Rest发生在柜台行走中、到达0.5秒内；Returning途中预约应完整走**原Transfer偏移点**再税/柜台（旧ReturnX/Y/Z不合格）；无订单时profiling或调用计数确认购买模块不再调用两项JSON capture。两组不同hero/装备继续保留原个人钱包与收据证据。此报告未执行NavMesh/Prefab/可见飞币/Console/编译/架构检查，不给这些项目passed。
