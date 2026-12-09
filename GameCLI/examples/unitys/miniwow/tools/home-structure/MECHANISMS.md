# Home 职责迁移机制与兼容契约

基线 `331c4d7323f36adce9079f8161f034f0f283d06b`。这是经用户批准的目录/职责重构，不是继续开发下一玩法系统。

## 参考和源码漂移

先读根/产品 AGENTS、产品技能、Oathx development-rules、development 源码学习入口及系统/实体/配置/UI/资源章节和对应模块技能。`source-drift.json` 保留559项入口的 stale 结果；未刷新该共享基线。已审本轮直接相关的系统生命周期、Widget加载/取消、事件派发、实体集合/持久化、VM/Metadata方法；未把整个索引称为逐行审阅。原业务参考用当前 Git 基线的方法正文，原作机制由既有 Inn/Hospital/Recruit/Tax交付承接，未访问原服务。

|实际参考方法/目标包|本轮沿用|必要差异|
|---|---|---|
|HomeVillageEntity.Snapshot/Commit/Restore、HeroEntity治疗方法|单份村庄候选、同次提交付款/库存/收益/服务状态、原deadline|治疗规则归HospitalEntity；Hero保留身份/钱包/健康与行动力投影，村庄仍持有实例与保存|
|HomeVillageEntity.Upgrade、BuildingEntity配置查询|原升级条件/成本/结果、负物品守卫与checked累加|升级规则归BuildingEntity；BuildingService代替误命名HomeHospitalService|
|RecruitInitial、HeroCollectionEntity.ActivateReward|首次125、已有英雄碎片、pendingRewards和receipt原事务|奖励规则移RecruitEntity.Rewards；实际居民/角色行走仍Home|
|HomeVillageRuntime.ReportProgress、TaskCollectionEntity|真实观察值/参数、首招自动claim既有行为|观察适配归VillageTaskObservations，不新增工单分支|
|HomeOpening/ UIHomeOpening各partial|原开场输入/对白/故事/资源释放与存档键|源码和资源归Opening；明确不新增第二套OpeningSystem生命周期|
|UIHomeOpening.Rewards、UIHome.OnUnref/ HomeRuntime.BindHome|同图标、同奖励飞行/遮盖/队列|通用奖励归持久UIHome子组件HomeRewardView，关Opening或Tax页不丢世界奖励；清理归UIHome|
|HomeSystem.Tax、HomeVillageEntity.Tax、原冻结战斗分账循环|实际英雄到点+0.5秒、个人钱包/税余额/collection receipt同一次Commit|独立TaxSystem按FunctionSystem10012在Home之前装配、会话期间常开，关页继续交税；TaxEntity仅规则|
|UISystem.OpenWidget<T>(Action<T>,Transform)、CloseWidget(Type[],Action,bool)|实际原生加载/取消map、widget层级和释放，不另造loader|Tax现Config async=false，打开回调同步完成；立即打开/关闭/重开已实测，不宣称异步在途已实跑|
|TaskGuideRunner.Start/Tick、HomeSystem.OnTaskPresentation ShowMain|同一已安装runner、真实事件同步交接|显式用户关Tax页才TaskGuideCancelled；ShowMain/会话退出/OnDetive关闭不取消交接中的新guide|
|HomeSafeArea、HomeOperationArrow、TownActorBinding|算法/serialized字段/GUID保持|按实际职责改名ViewportSafeArea/OperationArrowRenderer/HomeActorBinding；前两者无Home业务依赖归全局Common|

`SOURCE-CONTRACT-AUDIT.json`记录14组正文/类型等价，160条原生路径记录和83个原GUID一致。Hospital.Craft手工抽取保留原Add负产出拒绝、checked累加；此项与Building升级、Tax适配、世界奖励持有者变化另列人工差异，不冒称所有文件逐字不变。独立主审另复核原方法，最终签署由主会话负责。

## 状态与装配

村庄仍唯一持有库存、英雄钱包、恢复deadline、税与收据、招募和派遣。没有复制钱包/库存、恢复定时器、英雄AI或存档根。`HomeVillageSave`及Tax DTO字段名不变，格式仍5，键仍`home.homeentity.village`/`home.homeentity.opening`/`task.taskcollectionentity.chapterid`，无需新档升级或重建派遣。

Hero、Building、Hospital、Recruit、Tax Entity处理各自规则，Home保持真实世界导航/角色/表现和唯一Snapshot/Commit适配。Tax通过TaxOpenRequested、HomeMainRequested、HomeSessionClosing、HomeFacilityPresentationChanged、HomeRewardsGranted等现有事件通信，System不持有VM，不跨引用具体System。Master按10012装配Tax；普通关闭只关本系统页面，不卸载税到达消费者。

配置先Excel，`propFunctionSystem.xlsx`新增10012 TaxSystem后正式全量导出；`propOpening.xlsx`仅移动开场VideoPath。未新增商品/价格/任务/语言数值。自动生成物由正式导表产生，资产经AssetDatabase移动/制作，旧GUID不重建。`NATIVE-MOVES.json`、`FINAL-FILE-MAPPING.csv`、`EXCEL-MAPPING.json`与原始CLI记录可追溯。

## 运行工具边界

HomeStructureReview/RuleReview/GuideReview是tools中的外部检查程序集源码，仅编到被忽略Library；原生临时制作Helper完成后也从Assets移除并归档tools。实际Pointer工具核射线后送标准pointer事件；导航使用真实意图和运行时，不瞬移。ShowMain回归显式启动既有表1006001于已安装TaskSystem，属于引导夹具，不是自然任务推进；碎片重复转换只在真实存档的脱离副本上调用。正常新档与合法旧检查点的招募、制作、付款、税到达、领取、任务激活均分别标明。
