# MW-067 主集成者实施对应

本页记录实际阅读的方法与本轮目标，不代替独立验收。完整范围见主仓库共同计划；业务/界面开发者另维护所属机制证据。参考源码漂移仍为stale，原始输出在主产品 `client/Library/GameCLI/building-source-drift.json`，未刷新旧研究基线。

|原方法/配置|目标已有机制及本轮实施|所有权/提交点与必要差异|验证入口|
|---|---|---|---|
|BuildingData.LevelId/NextBuildingLevelCfg/IsMax/IsUnlock，tbbuildinglevel|既有BuildingEntity集合；按原ID*1000+level查当前/下级|HomeVillage唯一Snapshot/Commit；级别与场景对象分离，全原489行中本轮五建筑454级+既有墓地10级，另外25行不冒称新做|logic/audit_configuration.py；独立B01～B20|
|BuildingProxy.ConstructBuilding/UpgradeBuilding/OnBuildingConstructFinish/OnBuildingUpgradeFinish/ShowUpgradeView|保留HomeBuildingUpgradeRequested及成功/拒绝事件；显示expectedLevel执行时复核|原server ack本地适配为现有快照原子扣费/等级/收据；ConstructCountDown的3秒烟效与DelayFrame(14000/1000=14)结果并行，3秒后切模型，不新增升级计时|真实入口及同次调用整档、过期/重复、返回/重启|
|PlayerProxy.IsMeetCondition/GetConditionDesc及RegisterRedDot，原4类建筑条件|BuildingEntity从原所有条件输入校验；MapId读取已有explore.unlockedAreas|共享通关/区域/任务收据唯一真值；成本按物品ID汇总并完整展示，原面板只展示首项的不足据完整需求适配|合法输入与明确声明边界夹具；无补通关/区域|
|PlayerProxy.RequestGuildLevelUpgrade、UIGuildMainView.Refresh/OnClickUpgradeBtn，39条tbguildlevel|既有UIHomeSettlement/UpgradeSettlement；UI发送显示等级、立即锁按钮，成功结果释放后可再确认|真实DeployHero/Tax保持消费者；原静态Icons若与下级参数矛盾改显示真实下级值，旧文案行全部保留，新增A范围语言别名；HeroInitLevel/HeroMaxLevel/SupplyMax/AdventureTeamNum/Goods仅明确输出契约|39行源表/导出，缺料/门槛/过期/最高级/部署税率|
|UIGuildUpgradeView.OnShow/CloseView，当前徽章、上一等级Icons、新UnlockDesc|既有UIHomeSettlementUpgrade与DescriptionList；输出全39级UnlockDescriptionTextIDs|实际原表只有1级UnlockDesc非空；从初始1级升级到2～39时均空，不制造新说明或填充假列表|静态全表与实际晋升结果、关页/重开|
|UIBuildingPanel.Refresh/OnClickUpgradeBtn/PlayUpgradeEffect/DisposeUpgradeEffect，UIShopUpgradeView.OnShow|既有武器页与新增两锻造页；NormalFormula真实差集|tbitem.Icon为shop_icon_1～7图纸；126配方不使用成品装备图，完整装备制造仍后续|ui/formula-asset-request.json；动态结果与差集专项|
|BaseBuildingController.SwitchModel/HandleNotification/PlayConstructEffect/OnDispose，BuildingGameMode完成监听|现HomeOpeningScene/新世界投影，原生作者工具保留模型和挂点|原业务0秒与3秒建造烟效不同；医院首级已有表现不重复，所有模型/effect归所属世界生命周期|实录、model/GUID来源、清理及在途恢复回归|
|development UIShop.Bind/Invalidate/Unref，ShopSystem.Refresh/ConfirmPurchase/OnDetive|Widget拥有VM，System刷新实体与显式异步回调，使用现有UISystem/OpenWidget/CloseWidget(Type[])|不照搬reference旧示例库存、订阅lambda或额外代次；目标UISystem.loadingMap已取消关闭后的加载所有权|代码/架构、Metadata/Inspector与同态刷新/关开|
|目标UIWidget.Ref/Bind/Unref/Send；UISystem.OpenWidget/TryGetWidget/CloseWidget及loadingMap|沿目标实际重载，页面关闭局部Type数组，无第二页面仓库|SyncSprite路径由现UILoader消费；请求每次新建、来源由框架登记；新BuildingSystem10014按既有配置反射装配|正式导出/生成/编译、真实pointer与Console|
|TaskSystem.OnProgress、TaskEntity.Apply/Matches，84+38主线引用|VillageTaskObservations按实际buildingId和level绝对观察，TaskChanged时重放新激活条件|只从已经提交的唯一村落状态观察，TaskEntity拒绝未增加的重复绝对值；观察另沿原任务存储持久，重进可重放，不特判任务ID|参数矩阵、操作后与完整重启观察|

当前仅实施/配置提案，实际Unity编译及本轮功能、原过程/UI动态和规范三签尚未完成。R早期101004兼容是单独冻结基线，不冒称067最终候选。
