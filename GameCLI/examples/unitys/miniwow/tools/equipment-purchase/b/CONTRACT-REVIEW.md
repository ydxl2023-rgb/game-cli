# 英雄柜台购买：事务与路线契约复核

2026-12-07，B 只读审查（原源码被ignore的子目录已用rg -uuu补查）；M 负责正式实现与 Unity，R 独立验收。本报告没有运行 Unity、修改产品代码、Excel 或资产，也不宣称当前候选已通过。来源文件的本次哈希见 `source-hashes.json`；development 漂移原始输出见 `development-drift.txt`。漂移检查返回 stale；未刷新基线，未把全量索引当作全量审读。

## 结论与当前缺口

当前 `BlacksmithEntity.Sell` 在点击确认时直接扣英雄钱包、增加铁匠待收、换装备和加 sold；`BlacksmithSystem.OnAction` 紧接着提示成交、更新任务。这遗漏原作预约、英雄返程/交税、原柜台真实移动、到达后飞金币与等待、最后成交的过程，应补回。

保持唯一权威 `HomeVillageSave.blacksmith`、既有 `ReadHeroGold/SpendHeroGold`、`HomeVillageEntity.Snapshot → 校验变更 → Commit`。不建立第二钱包、第二英雄状态机、通用任务调度框架或 UI 加载器。既有 `BlacksmithEntity.Cancel` 只清页面选择，不应因关闭确认页删除已接受的预约。

## 实际源码链与沿用点

以下原作路径以 `research/code-study/managed/decompiled/HotUpdate/Zombie/` 为根，目标路径以 `client/Assets/Scripts/Systems/` 为根。

|原方法、输入与提交|目标已有机制|沿用及必要差异|
|---|---|---|
|`UIEquipmentDealView.OnClickDealBtn`：实际 HeroEquipMeta、选中 HeroData、个人 Gold 与价格检查；`ForgeProxy.DealWithHero` 将实际装备 id 加入 DealingEquipments，标记 hero.dealing，先回调关闭交易页，再发 DealEquipment|Blacksmith 实际 shelf.id、selectedHero/selectedEquipment；Home 聚合原子提交|点击仅接受预约，关闭确认；不得发 SOLD、扣钱包或加装备任务。预约成功不能依赖页面仍存活。|
|`UIEquipmentShopView.OnHide → ForgeProxy.ClearStorageData` 清 CurBuildingStorage 和推荐缓存；没有清 DealingEquipments|`CloseConfirmation/CloseBlacksmith` 与 UISystem 原加载所有权|普通关页只释放 UI。已接受预约继续由 Home 业务/世界投影持有。此前把此方法记为 UIShopView 是错误结论，现已纠正。|
|`BuildingHero.HandleNotification(DealEquipment)` 仅匹配 heroId；`BuildingHeroAI.GotoBuyEquipment` 对探索英雄先 SettleDelayModify/GotoTransfer，再 GotoRebirth、GotoTax、GotoBuyEquipment，移动倍率3.5|Explore dispatch、HomeTaxRuntime、ActorEntity.FollowRoute|先真实退出探索并返回 Home，再交本人税，再走柜台。不能设置 Home 冒充返程，不用玩家路线代替英雄路线。补读 `HotUpdate/ExploreSystem.cs`：SettleDelayModify仅Apply已缓存HP/Stamina/Exp/Lv/Report；`BuildingHeroStateExplore.OnBreak → RemoveHero(true)` 清地图实例、RequestHeroReturn、HeroComeback并发HeroFinishExplore，BuildingHero在原ExplorePoint恢复模型/位置，再走传送/税/柜台。不得替换成等行动力耗尽。|
|`BuildingHeroStateBuyEquipment.OnEnter` 用 Point_{buildingID}；MoveTo 后 BuyEquipmentProcess 启动飞金币，0.5秒后 `ForgeProxy.SellEquipment(equipment.id, hero.id)`；随后 BuyEquipmentWait 2秒|HomeScene/HomeNavigation 原导航，ActorEntity 世界位置与 Waiting，HomeRuntime 时钟|绑定原 `Point_60002`，真实到达、播放原反馈、0.5秒后唯一经济提交，再2秒完成等待。不能拿建筑 Collider/玩家交互点/TaxPoint 代替柜台。固定引用由 M 用 UnityCLI/AssetDatabase 原生绑定。|
|`ForgeProxy.OnSellEquipment` 成功 ack 更新 hero、移除实际 shelf 实例、反馈旧装备回收与战力变化|现有 Sell 原子变更、CaptureAttributes 和任务绝对进度投影|把原服务器 ack 替换为本地唯一原子 Commit，这是必要离线差异；不冒称已知服务器扣款算法。装备/任务在此时更新，失败预约不计数。旧装备沿用当前目标已实现的回架行为；原服务器回收经济未获扩展。|
|`BuildingHeroStateBuyEquipment.OnBreak` 仅当 targetEquipMeta 非空时发 exact equipment id 的 Break 通知，停移动/计时；OnExit 停计时；DeployHero 通知释放所涉英雄预约|Home session closing、部署提交、FightRuntime 既有接管|尚未成交可释放预约且无退款（此前未扣费）；已成交只停表现，不能回滚钱包/装备。到达A晚于取消A/新预约B时不能成交B。|

原作 `ForgeProxy.OnSecond` 每秒累计，15秒清 DealingEquipments 与 dealing 标志；它**没有**在该方法取消 AI 中 targetEquipMeta、StopMove 或发 Break。不能将这个事实误写成“15秒事务自动取消”，也不能据此新增自动退款/到期经济。本次应保留明确的中断清理，不在未查明剩余调用链前复制一个与实际返程竞争的15秒成交取消器。

场景提取 `tools/main-scene/scene.json` 的 Point_60002：id1023、sourceGameObjectId462、parent1326，记录的 position 为(-2.05999994,35.29999924,26.13999939)。这是提取层级坐标证据；实际导航必须读原生绑定 Transform 世界位置，不能直接把记录数字当 world 坐标。

## 最小预约与提交契约

1. **身份**：现有 blacksmith 内新增单一 pending 集合，每条持有 `purchaseId、equipmentId、heroId、buildingId、price`，必要时保留 recipeId 作为冻结展示输入。purchaseId 使用现有可持久化单调序列或新随机唯一值，取消后不复用；equipmentId 本身不足以区分同一物品先后预约A/B。一个英雄最多一条待处理，一件实际库存实例最多一个预约。不要另存 reservedEquipmentIds/dealingHeroes 等可从 pending 推导的镜像。
2. **接受**：从当次选中值构造预约；校验真实 owned hero、库存实例、职业、开放/建造、当时个人余额与当前战斗/集结不可用状态；只写预约。shelf 仍保留真实实例，但其他买家和重复按钮不能预约。页面显示“正在取货”及实际买家，不把预约当售出。
3. **到达**：Home 世界投影冻结该 purchaseId/heroId/endpoint；必须是该英雄实际 Actor 的 `Waiting` 且距柜台导航终点在允许范围，才推进0.5秒等待。仅 Waiting 不能证明走到柜台。传回明确业务身份，不能重新读取 selectedHero/selectedEquipment 决定成交对象。
4. **唯一成交**：在 Home Snapshot 上精确匹配仍有效的 pending，再核本人可购物、实际库存与价格、职业/拥有关系、足够个人余额。一次 Commit 同时完成 `个人钱包 -= price；铁匠 revenue += price；shelf 移除实际实例；原武器按既有规则回架；equipped[heroId]=实际实例；sold[recipeId]++；移除该 pending`。成功返回 detached 成交收据（purchaseId/hero/equipment/price 与前后余额/战力）；记录原始证据。失败不做上述任何部分变更，释放该预约并反馈明确原因。
5. **重复与迟到**：移除 pending 后相同 purchaseId 重发是无操作；新B身份不同，A不可消费B。幂等性由业务 pending 身份和 Commit 提供，不依赖按钮灰色、UI openingRequest、另加 generation 或永久第二账本。需要持久终局收据时留在同一 blacksmith 聚合，不能以另一钱包/框架替代。
6. **关页与退出**：普通关页不取消；确认前取消只清选择。真实动作中断、部署/集结接管、缺失柜台/不可达/加载失败释放尚未成交预约、停该预约持有的路线/效果。完整正常 Return 和重启加载时对未成交预约做明确取消并持久化，不自动收费；已成交保持原结果，表现可停止。此退出规则对应原作预约是客户端瞬态的事实，是最小离线恢复选择，不能宣传为原服务器断线恢复算法。不要让 DTO 默认值把旧档误解释成成交。

## 现有路线竞争与最小接入顺序

`ActorEntity.FollowRoute(Vector3[])` 只复制点、设 waypoint=0/Moving；没有 owner 参数。不能假定旧路线会自动释放。`HomeVillageRuntime.Tick` 目前先旧 MoveExplorer、再 dispatch、再 tax，最后 primary recovery；新购买模块随意插入 Tick 会导致后一模块覆盖前一路线。

- **探索**：`ExploreDispatchRules.Eligible` 已拒绝本人未交税，应同样拒绝该英雄 active purchase，其他英雄照常探索。当前公开接口只有 AdvanceDispatches/ArriveDispatch；没有主动返程。需在 Explore 规则所有者内补最小“购物中断返回”：沿用原作 `BuildingHeroStateExplore.OnBreak → RemoveHero(true)`，只保留中断前已经提交的真实成果，取消未完成事件的计时/地图实例、不虚构完成计数/发现/奖励；原作在ExplorePoint恢复实际世界英雄后才走GotoTransfer/Tax/柜台。目标通过现有Actor数据规则在原出口/返回绑定恢复世界投影，再复用真实Home导航走传送点、税点和柜台；这不是直接置Home并直接成交。原作自然耗尽的 `ExploreHeroLeaveState` 才有地图回原点tween，不能把其强行加到购物中断链。收到预约后不能让该英雄重新自动出发。
- **交税**：`HomeTaxRuntime` 仅对 dispatch Home 英雄安装税路线，按 receiptId 持有，真实 endpoint+.5秒提交。购买须等本人全部 pending taxes 已交且旧税路线从字典退场，才开始柜台。钱包只有净收益可消费，pending tax/玩家 Gold/税可领取余额均不能垫付装备价。
- **接管/迟到**：税和 Dispatch 的 StopRoutes 会调用 FollowRoute([当前位置])；如旧 route 字典未移除就装购买路线，旧模块下一次暂停会停掉购买。购买开始前 retire 前一持有者，停止时仅释放自己仍有效的 purchaseId 路线。利用现有业务身份/统一 Home Tick 的已确定互斥顺序解决，不在 Actor/各 Runtime 再造一套取消代次。
- **医院/旅店**：primary `recovery=Traveling` 会在税之后重新安装医院路线。购买需等恢复/休息的现有业务状态允许，保持原作“稍后自动前往”行为；不能以当前 Tick 顺序强行覆盖治疗。其余英雄也按现有 health/recovery 规则等待。
- **部署和集结**：原作 DeployHero 明确取消所涉英雄预约。目标 `ExecuteDeployment/FastDeploy` 的成功提交内处理对应人的 pending，rejected/unchanged 不误取消；`OnGather` 在 `entry.Gather` 冻结属性并创建 FightRuntime 前取消最终参战英雄尚未成交预约，不能等 BattleAssemblyReady 再取消。已成交装备可进本次冻结，冻结后不得有晚到购买写入来改变该战斗输入。不要把每次预览或打开部署页当动作接管。
- **完成等待**：成交后的2秒只属于表现/动作等待，不重复 Commit；等待结束再放回现有自动行为。关页不杀表现，Home退出/集结中断要释放实例和定时回调。

## 提交/取消结果及独立复验边界

|触发|经济与任务结果|必要观察|
|---|---|---|
|选择/预览、确认前取消|全账本不变|未安装英雄路线|
|接受预约后立即关页|钱/装备/sold尚未变|真实英雄继续返回/交税/走柜台|
|本人余额不足、库存被占、职业不符|无预约或精确释放失败预约，无扣款|另一英雄/另一预约不受影响|
|到柜台+.5秒成功|本人负price，铁匠待收正price；实际实例换装，sold+1|飞金币/金额/战力反馈，任务此刻更新，2秒等待|
|途中取消、集结接管、加载故障|未成交无任何经济变化|无孤儿预约/路线/泡泡/协程；A晚到不动B|
|成交后退出或回调重复|原扣款和装备只一次|Return到Stopped，重启仍一次；旧档默认空pending|

R 至少选两组真实不同英雄/职业/实例/资金：例如139与133的原目标交易，加138先从本人真实副本净收益取得资金后购买，不能拿玩家钱包代付。检查同件装备两英雄竞争、同英雄两件竞争、同实例取消A后重约B；探索途中下单、税点途中下单、完成税当帧安装购买、抵达柜台0.5秒内集结、原医院路线竞争、普通关页/重开、Return/完整重启、旧v2/v3及format3/4/5默认兼容。队伍属性在 Gather 前后分别抓取，换位/倍速不触发新成交。

录屏必须包含选人选装备、关页、英雄真实路线、到柜台反馈和成交后任务；保存实际射线、Actor路线/endpoint、预约ID、个人Gold/铁匠revenue/玩家Gold/税账本、装备实例与sold的前后快照。仅静态检查不能证明可见流程或原生绑定；本报告未覆盖 Inspector 目视、实际NavMesh可达性或动画资源效果。

## 规范与框架核对范围

已读适用 AGENTS、产品 Skill/运行时约定、共享 development-rules、development README/SYSTEMS/FRAMEWORK/AUTHOR-STYLE 与 Oathx index；实际涉及 Home、Actor 的 development 与 independent acceptance 技能用于交接边界。development 实际 `HomeSystem.OnActive/OnDetive/Refresh` 提供订阅配对、Widget.Invalidate 与XPluginUtility入口；`ShopEntity.ConfirmPurchase` 是确认重校验/单次消费参考，不是柜台行为替代。目标 `XEventModule.GenericCallback<T>` 返回void，Subscribe返回订阅ID；目标 `XPluginUtility.FireEvent<T>` 立即转发，PostEvent排队，均返回bool。经济提交必须在当前Home有效上下文同步落地后发布变化，不能把异步UI回调当成交条件。

未更改 development 结论文件或 source baseline；本次已纠正的两项局部事实（UIEquipmentShopView关闭、15秒仅清预约字典）记录在本报告。M 实现后执行当前候选的代码检查、架构检查、Unity编译与Console，R按Home/Actor验收和本表独立复验；不得复用上批静态通过作为本轮完成证据。
