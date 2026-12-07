# 当前交税动作接受购物预约：原同优先级重进复核

2026-12-07，B只读与隔离准备。正式文件未改，Unity未操作；R继续独占candidate01。SOURCE-HASHES记录实际参考/目标方法，本目录base/modified只供审阅；M集中合入并冻结新候选。

## 源码确认

`ConditionStateCell`自己的private bool初始值不是行为契约；真正注册在 `ConditionStateMachine.AddState(T,cell,bool canBreak = true)`，它调用SetStateMachine保存值；`CanBreak`直接返回该注册值。`BuildingHeroAI`注册GotoTax没有传false，只有GotoGather明确canBreak:false，因此当前交税状态可打断。

`BuildingHeroAI.GotoBuyEquipment`总是 `AddAction(GotoTax,new PublicParam{moveSpeedTimes=3.5f},isForceOverlap:true)`。Tax优先级20；CheckNextAction的force分支只在nextPriority>currentPriority时拒绝，同20允许；SetState也仅拒绝当前不可打断且未完成。随后OnUpdate对原cell调用OnBreak再进入新cell；不是仅替换排队参数。

`BuildingHeroStateGotoTax.OnBreak`停止英雄移动和本动作timer；OnEnter按新的3.5倍率从英雄当前世界位置重新MoveTo税点，到达后TaxProcess启动飞物品，再注册新的0.5秒税提交timer。故当前正在speed1前往税点，或已到税点等待0.5秒时，下购物订单都应让该Tax动作以3.5重进，不能沿用原arrival clock。

目标目前只在receipt变化/尚无route时看forge.HasPurchase选择速度；同receipt旧路线不重进，确实存在流程差异。

## 最小隔离补丁

`tax-purchase-upgrade.patch`仅改HomeTaxRuntime：TaxRoute新增一个 `purchaseId`，记录**实际触发该税动作重进的未成交购物订单**。不是取消代次、框架生命周期镜像或另一份经济状态。

每Tick从现有forge.CapturePurchases取一次detached数组；每个hero仅选其未committed订单。旧无route、新receipt，或者当前出现与route.purchaseId不同的真实未成交订单时，从 `actor.position` 重新CalculateTaxRoute和FollowRoute(PurchaseMoveSpeed)，新TaxRoute自带arrivalSeconds=0并保存purchaseId。

已经消费过相同订单ID时后续帧不重装、不重置等待、不重抽。订单取消/转committed/null不触发反向重装，路线和已开始的3.5速度/arrival clock继续；取消A后新的B使用新ID，准确触发一次新重进。receipt仍是唯一提交税经济身份，原HomeVillage提交幂等不改。

本补丁保留目标已冻结entry.slot税点导航，不扩展原随机税点算法，也不借重进增加新税/钱包/奖励。目标Actor.FollowRoute实际支持speedMultiplier重载，会覆盖实际route并设置Moving；原gotoTax的Stop旧timer由替换该唯一TaxRoute的arrivalSeconds实现，不加协程或另一个timer。

## 检查与影响复验

已运行git apply --check --ignore-space-change成功；base SHA与修改/patch SHA见BASE-HASHES。没有导表/编译/运行，不能视为独立验收通过。仅使用已有PurchaseMoveSpeed，M不需为本patch新增配置字段。

R在新冻结候选按差异验证两组：

- 英雄A正在speed1行走且同receipt时下单：下一真实Tax动作以3.5从当前点重走，purchaseId冻结且后续帧稳定；取消购物后不降为1、不倒走；税仍只交一次。
- 英雄B已到税点但等待不足0.5秒时下单：旧clock作废，新订单Tax重进后重新等满0.5秒；取消A后新B只再重进一次；同订单重复投影不延迟到永不提交。

补充确认有已committed订单的2秒等待不得触发新Tax动作升级；不同hero/不同receipt互不影响；集结、Return及迟到A→B仍使用既有routes清理和receipt/purchase精确身份，不新增取消世代。
