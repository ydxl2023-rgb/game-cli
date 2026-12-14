# MW-072 英雄物资与税金交接

以下为开发自测及静态核对。未操作 Unity、存档或工单，未参加独立验收。

|原方法与字段|目标消费者与本地差异|提交与核验|
|---|---|---|
|HeroData.GetTaxBag / GetTaxItemCount，tbguildlevel.Tax|TaxEntity.AccrueBattleIncome 按冻结税率和胜路实际击杀金币分给本人。全体参战者均调用 FightMaterialDrops.Assign，因此败路英雄也可拿通关材料。BattleSettlementEntity.CompleteRandom 按收据汇总 dropItems。|SettleRandomFight 同一候选内写个人净额与 attemptId + 英雄号收据。材料保留在 HomeHeroTaxSave.materials，未写玩家背包。旧战报不补抽。|
|BuildingHeroStateGotoTax.Check / OnEnter / FlyItemAnim / TaxProcess / OnBreak / OnExit|TaxEntity.IsPending 统一检查税或材料。沿用 061 的冻结槽位选 TaxPoint1/2，在本人所属 Home 场景实走。HomeTaxRuntime 用原 BuyAnimIcon、金优先、同类材料合一、每 0.1 秒起飞、0.25 秒二次曲线，朝向 60020 原 Bubble。中断清理飞物，重启依收据重新实走。|本人 Waiting 且到目标后计时 0.5 秒，HomeRuntime.OwnsTaxRoute 核对场景、实际英雄与收据。Explore 分派、医院、旅店、墓地、死亡和铁匠预约沿用互斥。多英雄并行，每人每次只取首张待交收据。|
|TaxProxy.RequestSubmitItem / RequestReceiveTax，UITaxMainView.Refresh|TaxEntity.SubmitHeroTax 通过既有 HomeVillageEntity.Add 将实物逐一转入玩家库存，不另扣税。保留提交历史，已提交收据不再构成随身物资。手领按钮冻结余额和请求号，ReceiveTax 仅发玩家金币。|提交与税余额、submitted、submittedUtcTicks 一次落档。手领并发到账余款保留，collectionReceipts 防重，TaxTime 只观察 collections。tbtask 60431、61417、61703、63499 为主线，50001 属 OrderTask。挂机保持未开放。|
|TaxProxy.RequestDailyReport，UITaxReportView.OnShow / OnRenderItem|UIHomeTaxReport 延用 SyncScrollRect，按北京时间实际提交日分组，展示待交、可领、已领、来源英雄、净收入与物资数量。开页跨日仅刷新今日总额，余额保留。|旧收据缺失材料时默认空集合，时间零单列历史，未提交旧税在实际交付时才记日。|

## 开发核查

- 源码漂移返回 stale，未刷新。development HomeSystem 的实体查询和同步 FireEvent、目标 XEntityManager.QueryEntity、XPluginUtility.FireEvent、UISystem.TryGetWidget、SyncScrollRect、UIResourceManager.LoadAsync<Sprite> 与目标医院路由所有权均作过核对。沿用同一村庄 Snapshot / Commit。
- Home.unity 原 TaxPoint1、TaxPoint2、60020 titleAnchor、OriginalBuyAnimIcon 均存在。已配置世界且战斗可用的英雄及 ActorID 为 125→1、127→9、129→6、133→7、138→12、139→10、143→11、145→13。均有角色名映射。新增材料图标路径及实际显示仍需导表后复核。
- 隔离 .NET 10 合成 DTO 测试使用实际 TaxSave、TaxEntity 和 Assign、CompleteRandom、Add 方法。三路四人、两胜、重复敌实例，毛额 42、净额 34、税 8、精英 2 份、通关 5 份。败路纯材料、错人拒绝、Newtonsoft 往返、重复交税与领取、UTC 16 时日界、旧场缺材料均通过。该测试没有运行 Unity 或自然玩家链。
- 局部 CodeVerify Roslyn 检查无错误，HomeScene.Initialize 原 OX020 为场景启动失败判据。完整架构、编译、动态画面、真实存档、材料来源及独立三签待主线验证。
