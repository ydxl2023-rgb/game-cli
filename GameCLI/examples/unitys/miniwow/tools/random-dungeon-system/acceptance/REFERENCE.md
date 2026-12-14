# MW-072 独立复核依据

本文记录验收准备期间实际查阅的来源和检查方法。未冻结，未签收。工具的静态结果不能代替原生操作、画面及账本证据。

## 原方法、差异与观察点

|原作调用及字段|目标消费与本地差异|需要见到的证据|
|---|---|---|
|Zombie.LevelProxy.RequestAdventureRandomEventView 和 Refresh 向服务器提交 areaID，分别派发应答和新列表。Create、Remove 通知按 item.id 增删。Receive 发送 areaID 和 eventID|ExploreEntity.DrawEvent、ReplaceEvents 与 HomeVillageEntity.SearchRandomEvents 本地生成，按所属地区及当前等级权重、同品质等权、原点去重。事件身份独立，旧无期限与已付、待领奖保留|同定义多实例，跨区切换、拒绝与重复扣费前后余额、收据、位置及期限，重开不变。关页面不算购买，手领按当前事件收据|
|Zombie.UIBattleSearchView.OnInitialize 按 IsGathered、余额顺序拒绝。OnShow 读取券大小图标、数量与背景，1 秒刷新，OnHide 停计时器。RefreshBattles 以小地图顶边中心为参照，横向 (x−360)×0.6，纵向 y×0.6，按 Quality 选页并播放 in|BattleSearchView.Present 以 1.5 倍设计坐标和向下负 y 投影，ExploreSystem.UpdateExplore 复用会话时钟。Level/BattleSearchPage 原画布 720×1560，小地图左上 (109,410)，刷新按钮 (220,1031)，RandomBattleCom 93×191|看原片的点位、品质图、倒计时、开关、扣券拒绝、旧事件移除和刷新动效。实际点击和画面证据分别保留|
|Zombie.UIExploreMapView.CreateRandomBossCom 以实例 ID 注册，状态 2 调 Receive，其余打开 BossEntrancePage。UIBossEntranceView 验情报、集结、费用和部署。HeroProxy.GroupMatchRequest 在应答后绑定 groupMap，设置 IsGathered 并通知|BattleSystem.OnRandomEvent、OnRandomGather、OnAssemblyReady → HomeVillageEntity.RecordRandomAssembly。在本地集结成功提交号角、阵容、税率、掉落与 attempt，已付换位不重复收费|验证初始费用、过期及资源不足拒绝，已付重启和取消，模型对应、部署资格、号角不会二次扣减|
|Dungeon.GroupBattleController.OnMonsterDropItems 按路发送掉落，UIGroupBattleMainView.DropBattleItems、FlyBattleItems 与 DungeonProxy.AddGroupBattleItem 管理逐路表现。FinishGroupBattle 等所有 idx 完成后发 FinishGroupBattles。UIRandomGroupBattleOverviewView.SetTeamItem 按物品品质降序、empty 控制器、延迟 i×0.3+0.2 秒逐路进入，CloseView 退出战斗场景|FightMaterialDrops.Freeze 与 Assign 本地采用正权重材料池、已杀精英和总胜额外次数，旧场不补。TaxEntity.AccrueBattleIncome 与 BattleSettlementEntity.CompleteRandom 在唯一结算事务落账，UIBattleRandomOutcome.Show 按真实路号映射清单|交战中、结算前后、返回、重启逐路核实。按敌方唯一实例、冻结槽位、奖励策略和胜路对账，确认三路清单、空态、统计入口、付费重试和两次自然来源|
|Zombie.HeroData.GetTaxItemCount 和 GetTaxBag。BuildingHeroStateGotoTax.Check 允许纯物资，OnEnter 实走原税点，FlyItemAnim 将金币放在物资前，间隔 0.1 秒、曲线 0.25 秒，TaxProcess 在到达后 0.5 秒发 SubmitItem 并清包。OnBreak 停移动和计时，OnExit 停计时|HomeTaxRuntime.Tick、StartFlights 和 HasArrived 绑定英雄、会话和收据。HomeVillageEntity.SubmitHeroTax 复核资格，TaxEntity.SubmitHeroTax 一次提交物资和税|原片核移动、到达、飞物和中断，时钟证据核提交时刻。跨日、零税、同英雄多笔、服务抢占、远行和重启均需验证|
|Zombie.TaxProxy.RequestInitData、RequestReceiveTax、RequestDailyReport、RequestSubmitItem 分开提交。UITaxMainView.Refresh 读 guildLevel.Tax 与余额，原挂机收益另行请求。UITaxReportView.OnShow 读 total 和 records，OnRenderItem 显示来源和英雄|本地按实际提交日北京时间汇总，TaxEntity.ReportDay 对无时间旧账保留历史，UIHomeTaxReport 显示收支。挂机另列 MW-074|独立核个人净额、未交税和物资、可领税、已领税及背包。材料不会因领取税款重复到账|
|Zombie.TaskProxy.OnTaskUpdateNotice、OnTaskListUpdateNotice → UpdateTask 接收服务器任务状态。tbchaptertask.TaskId 约束主线范围，tbtask.FinishConditionType、FinishConditionValues 和 FinishValue 指定参数与目标|BattleSystem.ReportProgress、ReportSearchProgress 和 TaxSystem.RefreshTaxPages 重放本地绝对计数，经 TaskEntity.Matches 参数校验。91 为胜利，112 使用实际胜场地区品质，127 只计付费搜索，TaxTime 只计税领取|主线 26 处各自实际观察，后续任务使用声明输入并说明尚未自然解锁|

## 检查口径

源码漂移结果为 stale，未刷新基线。目标 LocalPackages 中 XEntityManager.TryGetEntity(string, out XEntity) 从已安装字典查询。development 的 LoginSystem 在后续读取前检查返回值、类型和对象有效性。UISystem.CloseWidget(Type[], Action, bool) 按类型逐个调用单控件关闭，完成后回调。恢复已付场需要另查 Runtime 的生命周期，不能从页面关闭推断战报和税点收据已处理。

`independent.py` 独立读取原表、正式 bytes、原资源与预制件序列化引用，核查地图、五波、怪物、攻击、物品、主线来源及资源就绪门禁。静态工具通过并不意味着完整业务通过。世界角色取村庄主角 ActorID 或招募角色独立 ActorID。战斗位置分别核 textModelIds、nativeModelIds、monsterIds，以及和它们对应的并行数组。CodeVerify 的 code、architecture、naming 输出分别保留，架构检查仅覆盖静态可识别依赖。反射、运行时订阅、重复到达、异步关闭、动作次序及屏幕可见性另行人工核验。
