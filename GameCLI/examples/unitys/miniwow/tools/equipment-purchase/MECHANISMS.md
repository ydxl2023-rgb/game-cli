# 铁匠柜台购买补齐

2026-12-07。用户明确要求“不得简化原作流程”。本次修复原先确认购买即刻扣钱/装配/推进任务的缺口；旧离线首版记录不能证明用户批准过省略走柜台。

## 原方法与现有机制

原作路径以 `research/code-study/managed/decompiled/HotUpdate/Zombie/` 为根。

| 原方法/输入/状态/提交 | 目标机制与本次接入 |
| --- | --- |
| UIEquipmentDealView.OnClickDealBtn → ForgeProxy.DealWithHero：实际装备实例和本人余额，先登记预约，关确认窗口 | BlacksmithEntity 单一 transient orders 持有 purchaseId/equipmentId/heroId/recipeId/price；页面选择与预约分开。确认不写经济存档。普通关页保留预约。 |
 | BuildingHeroAI.GotoBuyEquipment：若在探索先 SettleDelayModify/GotoTransfer，再 Rebirth/Tax/Buy；速度3.5 | 复用 ExploreEntity、HomeExploreDispatchRuntime、HomeTaxRuntime 和既有 ActorEntity。已有返程不被跳过，已经开始的治疗/用餐先完成，交税后再安装原柜台路线；未付费的去医院行走按原较低优先级让路。不增加第二英雄或导航框架。 |
| BuildingHeroStateExplore.OnBreak → HotUpdate/ExploreSystem.RemoveHero(true) → HeroFinishExplore：移除地图实例，在 ExplorePoint 加原入口偏移恢复世界英雄 | RecallForPurchase 取消尚未完成的本地事件，不伪造计数、奖励或扣能。已提交结果保留。Recalling 使用原出口与入口偏移分布，ActorEntity.WarpTo 只恢复原世界英雄；随后真实导航至传送点，ArriveDispatch 后才可交税/购物。不能把自然耗尽的 LeavingMap tween 强加给主动打断。 |
| BuildingHeroStateGotoTransfer → BuildingGameMode.GetTransferHeroPos | 复用原点及15位置的序列/反向二进制分布，实际计算原 NavMesh 角点。原入口偏移沿 BaseBuildingController.GetExecuteHeroOffsetPos 的 Entrance 分支。 |
| ExploreComeback → GotoTransfer3；正在GotoTax时购物以force同优先级重进 | 自然Returning的旧英雄home终点已纠正为原Transfer偏移点，倍率3；购物不能打断该高优先级动作。TaxRoute用触发此次升级的真实purchaseId关联参数，新订单从实际位置重进3.5并重置到达后0.5秒；重复投影不重进，取消不倒退税动作。 |
| BuyEquipment.OnEnter → Point_60002，真实 MoveTo，再 FlyGoldAnim；抵达0.5秒才 SellEquipment | HomeScene 原生绑定原 Point_60002（场景GUID e16c68617223c404ca3f8004f6872337，fileID2111337437）。HomeEquipmentPurchaseRuntime 冻结订单与真实终点，Actor Waiting 且在终点范围才开始0.5秒钟。 |
| ForgeProxy.OnSellEquipment：服务器ack后换装备/货架/英雄值；BuyEquipmentWait2秒 | 通过 HomeVillageEntity 的唯一 Snapshot/Commit，在同次提交中扣本人钱包、加铁匠待收、转移装备、回架旧装、sold+1。提交后才 MarkPurchaseCommitted/发布完成，保留2秒动作等待；原存档结构不增加第二账本。 |
| 原10枚 big_gold，每0.1秒一枚，0.25秒Bezier；金额在抵达0.6秒开始原1.75秒动画；成功2秒反馈再4秒装备泡 | 原素材/字体/曲线和原世界挂点由原生作者保存。购买表现和成功反馈分别自然释放，2秒动作等待结束不截断后4秒装备泡。文本引用通过序列化的 Caption 组件随模板克隆，不运行时搜索固定UI。 |
| Buy.OnBreak/OnExit、DeployHero；UIEquipmentShopView.OnHide只清UI缓存 | 部署成功/合法集结释放所涉预约，拒绝或不变的部署不取消。正常Return和系统停用清 transient orders；Home卸载先清实际路线/实例，再释放原Actor。旧A标识无法成交新B；已提交不退款。 |

原 ForgeProxy.OnSecond 的15秒行为仅清 DealingEquipments/dealing缓存，没有停止AI target或发Break；不将其误实现为15秒经济到期/退款规则。订单身份是实际业务关联，不新增取消代次或并行生命周期镜像。

## 必要离线差异与覆盖限制

原服务器购买ack的 beforePower/afterPower 没有客户端权威计算公式。当前离线产品已有真实攻击/生命/护甲输入，故保留原反馈阶段与艺术资源，明确显示这三项实际前后属性，不把它们称为原 CombatPower。旧装备回货架沿用现有已交付行为，不扩回收金币、升级或养成规则。断线后未成交预约丢弃对应原客户端 transient 的性质；已经落盘的交易保留，不冒称还原服务器断线算法。

当前离线探索没有原服务器的延后报告缓存。主动打断仅保留已经真实提交的本地事件结果，未完成的事件不制造收益。此差异与原 SettleDelayModify 应用已收到数据的职责对应，不能宣称已实现缺失的服务器报告。

参数先改产品 propBlacksmith.xlsx（3.5/0.5/2及原品质/阶/星），文案先改propCommonText.xlsx，再用正式 e2cs 导出。作者读取正式导出表；研究 JSON 保留来源证据。无手写生成类、YAML、独立钱包或重复加载器。

候选02修订：原自然返程3写入propExploreDispatch.xlsx正式导出；成功只保留原世界反馈及已打开铁匠页内提示，关闭页面后不再新增阻挡式成功弹窗。必要离线属性反馈采用完整三行、原字体，在原305宽内调整专属矩形并扩高；实际1080和安全区由R复验，不能把字体离线测量当作运行通过。缺失柜台/路径释放未成交预约并明确反馈；不把资源错误报成“没有选装备”。

候选03纠正实际动作速度：原BuildingHero.baseMoveSpeed为3.2，不是早期Town绑定的4。倍率3.5应为11.2，原自然返程3应为9.6。propExploreDispatch.WorldHeroMoveSpeed先源表3.2再导出；FollowRoute第三可选参数仅让本批购物、税、Returning/Recalling使用该原基速，其他旧默认路线/手动玩家输入不改。实体保留实际路由倍率，ActorShape沿现有状态机同步run及原倍率/1.5规则，同clip不逐帧重启，到达/停止/解绑恢复1。没有新增AI状态机或动画取消代次。02经济、任务和已验证的UI资源完全未变，最终R需实读位移、速度及动画TrackTime，不能只看参数3.5就称原速度正确。

候选04服务竞争：原实际Healing2/Rest3高于Tax20/Buy99，未付费GotoHealing970较低。之前把所有非Complete恢复都视为高优先级不正确。目标已有RequestTreatment只写Traveling，真正到院BeginHealing才扣药/本人钱，因此仅阻挡已经开始的Healing/dining；税在这些服务中只退自己的路线、保留待交收据。医院低优先路线先于其他owner安装而退场，保留Traveling意图，高优先工作后从当前点恢复；到实际末角且Waiting才触发原付款。R在03真实复现Rest仍进行时税提交，04针对该缺陷修复；费用、净额/税计算与记录没有变化。目标服务仍是原有两阶段粒度，不把本次协调宣称为补了原全治疗队列/末段行走AI。

已读 development README/SYSTEMS/FRAMEWORK/CONFIGURATION/AUTHOR-STYLE 与 Home/Actor 开发技能。漂移559文件/196变化，未刷新过期基线。核对目标 XEntityManager 的实体生命周期、XEventModule.GenericCallback 的 void 返回及 XPluginUtility 的即时事件调用；原开发示例 ShopEntity.ConfirmPurchase 的确认重校验被沿用，商城即时交付没有拿来替代世界柜台行为。原生编辑器制作、静态符号检查、Unity编译、运行录像及独立验收分别留证；库存清单不代替方法学习或Inspector目视。

详细原始方法/资源输入与哈希见 a/MECHANISMS.md、a/resource-inventory.json、b/source-hashes.json；契约复核见 b/CONTRACT-REVIEW.md、b/INTEGRATION-REVIEW.md。当前独立验收结果以 acceptance/REPORT.md 为准，不能用本说明当通过证据。
