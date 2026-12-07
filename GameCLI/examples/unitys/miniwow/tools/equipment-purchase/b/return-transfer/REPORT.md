# 自然返程目标纠正与最小补丁

2026-12-07，B只读复核；正式文件未改、Unity未操作。R继续独占candidate01。本目录只有base/modified审阅副本、最小patch与来源哈希。development-drift-return.txt在上一级，最新返回stale（559文件、196变化），未刷新基线。

## 更正过期结论

此前INTEGRATION-REVIEW建议“Returning保持到达再购买”只解决提前中断，**没有查清该路线的现有终点**。实际目标仍使用每英雄ExploreDispatchHero.ReturnX/Y/Z（原home位置），不是原Transfer；因此保留旧路线仍缺原作传送步骤。“真正ArriveDispatch(Returning)即已完成原Transfer”这一推论无效，已撤回。用户要求不得简化原作流程，不能以旧通过记录豁免此缺口。

## 实际原方法与目标机制

- 原 `BuildingHero.HandleNotification(HeroFinishExplore)` 在原ExplorePoint恢复世界模型/位置；自然完成分支调用 `ai.ExploreComeback()`，中断分支SelectAction。
- `BuildingHeroAI.ExploreComeback`（266起）直接排 `GotoTransfer.PublicParam.moveSpeedTimes=3f`，再SelectAction；**不是**回英雄home点。
- `BuildingHeroStateGotoTransfer.OnEnter` 直接 `hero.MoveTo(gameMode.GetTransferHeroPos(), callback FinishState, param.moveSpeedTimes)`。GetTransferHeroPos使用共享0..14索引和RadicalInverse，返回原TransferPoint±2.5范围偏移。
- `BuildingHeroStateBase.GetPriority`：GotoTransfer9、GotoTax20、GotoBuyEquipment99。`AI.CheckNextAction` 对普通动作仅允许更小优先级打断、force仍不能以更大数打断；因此购物99不能打断正在执行的Transfer9。
- `GotoBuyEquipment` 只有尚存在ExploreHero时才额外排Transfer3.5；自然探索已RemoveHero后收到购物不会再加一个3.5 Transfer。故自然Returning途中下单应继续**同一条原Transfer3**，到点后税/购物，不重复Transfer、不重新Warp、不改成购物3.5返程。
- 原 `BuildingHero.MoveTo` 算实际NavMesh path，按倍率改变run/walk；`MoveFinish` 先恢复idle/倍率1，再调用动作完成。目标 `ActorEntity.FollowRoute(corners,speedMultiplier)` 是实际支持的重载，沿用现有逻辑Actor位置/Waiting与世界route identity，不加AI框架。

目标实际顺序仍为 purchase.Recall → dispatch.Tick → tax.Tick → recovery → purchase.Tick。`RecallForPurchase`与Home wrapper当前已经对Returning返回false；dispatch真到点→ExploreDispatchArrived→Home Commit后，tax/购买才能开始。仅改世界Returning的导航终点/倍率即可，不改dispatchHome定义、经济、任务/税/事件计数。

## 隔离补丁

`return-transfer.patch`只改HomeExploreDispatchRuntime：

1. Returning和Recalling共同取私有 `GetTransferPosition(Config.ExploreDispatchSetting setting)`；原有15索引/RadicalInverse算法原样抽出，不能为Returning另建索引。
2. Returning从**当前实际Actor位置**走原offset Transfer，速度读取 `setting.ReturnMoveSpeed`。M已确认源表新增ReturnMoveSpeed=3、正式导出；补丁依赖该生成属性，B未手改生成代码/Excel。
3. Recalling保留现有原Exit偏移恢复、3.5倍率；其Warp代码仍只位于Recalling分支，不扩到Returning，避免购物时重复恢复原入口。两个状态都维持到达前非Home，到达后同一ArriveDispatch提交Home。
4. Departing、钱包、章任务、冻结输入及UI完全不动。ReturnX/Y/Z留在旧表以保兼容，不再当作此自然返回动作的目的地。没有新增返回存档阶段、额外加载器、取消代次或额外世界路线。

已对**当前正式基线**运行 `git apply --check --ignore-space-change .../return-transfer.patch` 成功，仅检查未合入。BASE-HASHES.json包含base/modified和patch哈希。当前生效的旧Returning路线不要在R实跑中热改为新route identity或强制回入口：M在R移交后集中合入、重新冻结，未来/重启恢复时新装路线直接从实际恢复点去Transfer。不能因校验缺少新源表字段而手写生成属性。

本最小补丁纠正自然Returning的原Transfer步骤；原自然HeroFinishExplore的入口分散偏移尚不在目标Returning里生成，本补丁依照M明确要求不新增Returning Warp，不将其误称为已补齐所有原NPC AI。源模型恢复与入口偏移若需进一步还原，应在其实际来源恢复入口核对，不能在购物时反复Warp补偿。

## 必要差异复验

R在新候选覆盖自然Returning无预约与Returning途中下单各一例，读取世界route终点属于原offset Transfer且速度倍率3；中途下单前后dispatchId/route不变，无重Warp/转向回入口，真到达后才Home/Tax/柜台。另用正在地图Moving/Executing时下单对照Recalling3.5与一次Exit恢复，核两分支共享transfer序列、等待不会重抽offset。旧v2/v3及format3/4/5仍按现有恢复入口生成Actor，不得让旧home点作Transfer通过。

这是静态源码纠正和隔离patch，不代表Unity编译、原NavMesh可达性、帧播放或可见录屏通过；M源表导出、合入冻结后由R按影响复验。
