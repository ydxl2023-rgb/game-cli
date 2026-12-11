# R 静态预审

2026-12-08。R只读当前开发中源文件与正式导表输出，未操作Unity、未参与实现。当前未冻结，**不是最终代码/功能/UI签收**。独立发现见[DEFECTS](DEFECTS.md)，需要开发修复并在最终候选复验。

本次实际复核：InnEntity全文件（服务schema/迁移/请求/到达付款/截止完成/自动/取消/资格），InnSystem全文件（会话附件、时钟、手动/自动事件、收入呈现所有权、任务观察/关闭），HomeVillageInn全文件及HomeVillageEntity构造/Snapshot/ExecuteInn/Commit/购装提交；BuildingEntity.GetServices；ExploreDispatchRules.Need/AdvanceDispatches/Eligible/InitialPower/AvailablePower；BattleDeploymentEntity.IsEligible与HeroEntity.RequestTreatment/BeginTreatment；HomeVillageRuntime.Tick、HomeTaxRuntime.Tick、HomeEquipmentPurchaseRuntime.Recall/Tick、HomeInnRuntime.Tick/Clear和HomeScene.CreateActorDefinitions/ShowVillage/CalculateInnRoute/LateUpdate、HomeInnWorldView.Present/Finished/Clear。原领取实际调用另核BuildingGameMode.TriggerEnterBuilding→ReceiveResAnim→BuildingProxy.RequestReceiveBuildingGold/OnReceiveBuildingGoldNotice→BuildingPlayer反馈。

|机制|当前只读结论及仍需运行核对|
|---|---|
|存档唯一性/事务|新增inn嵌入HomeVillageSave，付款、食物、本人币、收入、服务字段由同一个Snapshot/Commit落盘；业务仍在InnEntity，System只编排，无VM缓存。需真实前后账本证明，没有以静态宣称原子性实跑通过。|
|迁移|仅当inn缺失迁移；旧innCrafts归历史实际首产物；在途旧deadline直接保留并清旧字段，不再付款/退款，不更改dispatch。M新增paidGold只描述新付款，旧记录默认0不重放支付。到期后的世界出店位置存在INN-R01。|
|去店/名额|GoingToWait/Waiting不占名额，GoingToRest/Dining计入容量；到店CheckService再次按最终价/库存/资格核对；失败返回等待。visitId+heroId+phase匹配防止旧路线消费新请求。需真实满员/资源竞争/迟到及路线证明。|
|生产|手动同事务即时扣发/逐产品计数；auto有workId/product/deadline，实际提交前复核目标，退出附件重置未提交工作并保留开关，已支付服务不改。当前按第一未满配方缺料即暂停，补料续做；需真实3秒及并发证明。|
|恢复单位|主energyPercent、非主dispatch.stamina分别唯一；非主按用户本轮批准Ceil(capacity×percent/100)，截容量。开发B发现主percent>0而Explore floor原单位=0的停死，M当前改自动判断实际原单位。R新增31/51低档重复真实付费→再探索用例，尚未实跑。|
|动作仲裁|IsInnServing覆盖GoingToRest/Dining/Leaving，接入Explore、BattleDeployment、医院、购装和税；未付等候让高优先工作，付费deadline仍完成。需实跑各竞争及Home世界暂停/恢复，静态不能证明路线互不覆盖。|
|收入|原世界范围进入事件→单一incomeFlight→原五币表现完成→唯一收据转玩家金；新收入保留在pending，个人币/税不混。正常中断回收transient呈现不会退款，需真实领取/取消/重启和飞币核对。|
|任务|按state.inn.crafts真实productId报告绝对制作次数，UseCostItem读取innMeals完成数，ReceiveBuildingGold读真实领取收据数，未见本次旅店任务ID专用完成分支。需激活/完成/重进真实观察互证。|

独立配置审计已执行纯文件读取：`client/Library/GameCLI/InnSystem/acceptance/configuration-preflight-independent.json`，200级/1050Goods逐项与原表及批准修正一致，150六档负索引修正、150原0秒，配置通过。没有运行系统/导航/UI/迁移通过结论；后续正式候选再次核哈希及受影响配置。

读取版本（SHA256，开发中可能继续变化）：

- InnEntity `429edb684869583d29bea02265fb985f8eb8ba9b971405ce5ffa354049eb9424`。
- InnSystem `f5dde8074108a5cee71d73c5bfee971157ccb6b7ea06d0c9a458ca6888df93a6`。
- HomeVillageInn `daa401e52d55cd2d43abb9ef8d3dd5f315b85a815a9a792fcde6a1cfd7b2a0b6`。
- HomeVillageEntity `07b5e1ce5573521b60cf170a813ad3b7843b4f4ae4596ed596d11808191bf272`。
- HomeScene/HomeInnRuntime见缺陷记录。

M提供的首compile/Console0和architecture-preflight成功仅作开发交接输入；R未运行或签收这些检查。最终仍要当前完整代码/架构/编译/Console、人工职责与原作风格、真实点击/视频/实体账本、完整用户原档恢复分别满足后签三类结论。外部observer/脚本尚未编译装载，不能成为已采集证据。
