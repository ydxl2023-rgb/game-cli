# 逐英雄恢复与存档契约

本契约属于旅店 MW-064，供后续探索系统复用；不表示完整探索、地区解锁或后续章节已交付。实现候选及运行结论见独立验收报告。

## 唯一数据与单位

`HomeVillageEntity.Snapshot/Commit` 是库存、个人钱包、收入、服务与恢复的共同事务边界。`HomeVillageSave.inn` 嵌入原村庄存档，不新增 PlayerPrefs 键。UI 和 Home 世界只消费 detached 快照。

- 主英雄唯一行动力为 `energyPercent`，容量 100；Explore 以现 `InitialPower` 将它换算为可执行整数单位。不要回写 UI 百分比或复制一份 stamina 作为主英雄真值。
- 非主英雄唯一行动力为已有 `explore.dispatches[heroId].stamina`，上限为同记录 `staminaCapacity`。旅店不会重建 dispatch 来补满。未建立 dispatch 的新英雄保留原初始化机制，满状态不能请求付费恢复。
- `InnEntity.ReadPower(saved, heroId, out capacity)` 同时读取值与单位上限。恢复主英雄直接增加食物百分比；非主按用户批准的 `CeilToInt(capacity * recoveryPercent / 100f)` 增加并截上限。当前容量 5 的 5%/15% 均增加 1。这是本地批准算法，不是原服推断。

## 输入、名额和提交

手动意图为 `ReqInnRest.heroId`；自动耗尽服务由 InnEntity 的已存在 dispatch 消费者触发。首次 60110 手动适配不会推广到全部英雄。主英雄百分比大于零但换算原探索单位仍为零时，继续真实付费用餐直到可出发，不填满状态。

`GoingToWait → Waiting → GoingToRest → Dining → Leaving → Complete` 明确区分意图、名额、付费和离店。`GoingToRest` 与 `Dining` 占原容量；Waiting 没有扣费。释放名额或补货后重检原配置顺序，不宣称严格 FIFO。

Home 使用原 RestWaitPoint/RestPoint 和现 ActorEntity/NavMesh。`InnHeroArrived` 携带真实 HomeInnRuntime 的 `routeOwner`、visitId、heroId、phase；InnSystem 仅接受当前 Ready Home 附件且自身 meal coroutine 仍存在的到达。Entity 再核访问身份/阶段、库存、本人最终价、资格和名额。付款、食物、收入、冻结效果与 deadline 一次 Commit。页面关闭不取消已付费服务；取消入口只取消未付费访问。

`IsVisiting` 阻止未结束的休息意图被被动探索抢走；`IsServing` 保护已保留/付费/离店阶段免受医院、购装、税与集结接管。各系统继续使用自己的现有优先级、回城和动作清理，不增加 AI 框架。Explore 读取唯一行动力，不直接完成旅店、支付费用或改服务阶段。

取消只提交未付费访问的Complete，不修改本人金币、食物或行动力。Home每帧在任何新动作装路线之前调用`HomeInnRuntime.RetireRoutes`，先停止已经失去访问身份/阶段的旧旅店路线，再保留既有探索、税、购装、医院及旅店服务呈现顺序。后续探索不得以“已经进入Moving状态”替代实际世界出口到达；这一清理顺序避免旧旅店取消覆盖新路线，无需给Actor新增代次或复制动作所有权。

正式ExploreDispatchHero当前包含125/129/133/138，仅为现有机制代表输入；上限仍6。Inn不会为未建立行动力消费者记录的英雄制造一个低行动力记录来出售恢复，也不把战斗的部署槽等同原临时Group或旅店资格。138首个新记录仍由既有Explore初始化，已存在的记录保持，不因配置增量重建补满。

## 截止、反馈与释放

支付时保存真实 UTC deadline 与恢复效果；`InnEntity.Advance` 到期才在同事务写唯一行动力、实际 recoveredPower、mealReceipts 和 innMeals。重复推进不再恢复或收费。允许原零秒服务，不增加一秒下限。

Home 在 Leaving 把实际英雄恢复到原 RestPoint/Hotel 偏移并启动独立 in2 反馈，同帧确认 Complete，随后原探索可以选择下一动作。反馈自己走完，不将 1.75 秒视觉时长设为新的业务等待，也不因新 visit/探索截断。Home 卸载释放路由和反馈；业务 deadline 不由场景计时。

## 旧档迁移

仅 `inn == null` 时迁移。旧 `innRestEndTicks != 0` 成为主英雄 Dining，保留原 deadline；旧已扣食物/本人币、收入及已有收据/计数原值保留，不退款、不重收费、不重建 dispatch、不初始化行动力。legacy 访问的 paidGold 保持零，避免重播付款表现；到期恢复照新单次收据处理。

旧全局 innCrafts 来自历史首配方，只迁入该产物的 crafts，不复制给所有食品。旧总数继续保留历史，不用它给每种产物报告任务参数。以后 CumulativeBuildItemTimes 按实际产品，UseCostItem(60017) 在恢复完成时报告，收入领取在真实领取收据后报告；均通过通用观察而非任务ID专用完成。

自动生产与付费恢复分开：开关持久，工作身份/原料/目标在提交时复核；Home附件安装和正常停用清除尚未提交的生产工作。退出期间不追产；付费用餐仍按原 UTC deadline 完成。独立卸载、重登、完整重启的最终通过范围以 R 原始结果为准。
