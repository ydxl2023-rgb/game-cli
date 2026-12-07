# 铁匠原作购买流程独立验收

R准备，2026-12-07。当前为离线计划/工具准备，**未操作Unity、未改产品实现、未取得本批冻结候选或执行租约，任何用例尚未通过**。M先保护用户当前Play；R只在M明确给出冻结manifest、编译/静态结果和Unity独占后执行。不得简化原作流程是本次明确要求，不再把前批即时成交视为批准差异。

## 先交付一条当前真实链

第一条输入必须来自M本次新保护的当前用户档副本，验证来源、typed/native全命名空间、双备份及SHA；不能拿184623新档、1321/0857、上批fixture或其他旧测试档代替。先用真实4-4法杖110004→139：当前货架无该法杖时才走原制造，已有时复用其真实instanceId；原英雄列表和确认按钮经实际射线点击，仅预约，展示前往气泡并正常关闭交易页让实际英雄走向Point_60002。不得直接调用实体成交、Warp/改position、Actor.Update假推时钟、设置任务、补钱包/材料或手造到达。

开跑后先读一条完整真实链，再扩取消/竞争，不等待全部专项就绪。139成功后顺原任务到110003→133，保留两个实际起点、路径角点、ActorID、equipment instance、价格、钱包、柜台点和耗时差异。货架/个人钱包/铁匠待收/成交计数/装备/任务进度的改变必须发生在真实到达后的原0.5秒，不在确认、关页、显示重建或飞金币完成时提前提交。

## 原方法→目标已有机制→本批差异

| 实际原作方法/输入/状态/提交 | 目标已存在机制 | 验收与允许差异 |
|---|---|---|
| ForgeProxy.DealWithHero(meta,hero)只登记DealingEquipments、hero.dealing并通知DealEquipment；BuildingHero.HandleNotification接入 | BlacksmithEntity选择/货架，BlacksmithSystem UI请求，HomeVillage唯一聚合 | 确认预约不扣个人钱、不移货架、不装备、不增加sold/revenue/任务。不得把预约回执当成交。离线不调用原服务器，沿唯一聚合原子提交。 |
| BuildingHeroAI.GotoBuyEquipment：探索英雄先SettleDelayModify及GotoTransfer，再GotoRebirth、GotoTax，最后GotoBuyEquipment；speedTimes3.5 | HomeExploreDispatchRuntime、HomeTaxRuntime、ActorEntity/ActorShape及HomeRuntime唯一推进 | 核实际需前置的英雄真实回村/重生/交税；不得临时显示个假走路英雄。测试输入无对应前置时明确not-applicable，不据此称完整竞争覆盖。 |
| BuildingHeroStateBuyEquipment.OnEnter查Point_{building}，显示GotoBuyEquipmentBubble，hero.MoveTo该点，完成才BuyEquipmentProcess | HomeScene.CalculateActorRoute实际NavMesh完整角点，ActorEntity.FollowRoute复制角点，HomeEntity.Update逻辑时钟；Shape只投影 | Point_60002须本批原生绑定且GUID/源点映射可查。R读实际绑定/路径/Actor位置/方向/phase，不用NPC碰撞center替代柜台，不通过新一套导航或钱包。 |
| BuyEquipmentProcess一到达就FlyGoldAnim；0.5秒signal后PopupMoneyCom与ForgeProxy.SellEquipment(equipment.id,hero.id)，清target/前往泡，进入BuyEquipmentWait | 单一Home购买流程owner负责到达/等待/提交，Blacksmith/HomeVillage负责复核与原子经济；既有UI加载/资源机制 | 到达前及不足0.5秒时经济不变；首个满足条件的真实tick可提交一次，考虑单帧步长容差，不把轮询延迟当业务早提交。飞金币是表现，不得反向控制权威成交。 |
| FlyGoldAnim：英雄tips+1→建筑tips-1、中点+2，面向柜台，0.1秒×10图标、0.25秒Bezier后Dispose；PopupMoneyCom再等0.1秒后显示Price | 原生已绑定英雄/建筑tips、共同图标资源及现有表现时钟/清理 | 核真正英雄起点、柜台终点、方向/飞行与自然释放；材质/资源引用单列。离线页面类型可按UGUI适配，不允许只在右上角飘一串数代替柜台原效果。 |
| OnSellEquipment成功ack更新hero、移DealingEquipment/Storage、通知SellEquipment；BuyEquipmentWait原2秒后SelectAction | 村庄唯一Snapshot/Commit、真实装备/交易计数投影，Actor归还原调度 | 唯一equipment移交、本人钱包减Price、铁匠待收加Price、sold增1、装备/任务同次提交。已有“旧装备回货架”是既有本地行为，不能暗扩养成/出售规则。原2秒等待/回归动作须有实际覆盖或具体差异说明。 |
| OnBreak关前往泡、hero.dealing=false、通知BreakHeroBuyEquipmentAction、target=null、StopMove、Stop(signal)；OnExit Stop(signal) | HomeRuntime/场景卸载、系统Unsubscribe/UISystem.CloseWidget、Actor/表现释放 | 走路和0.5秒等待均可取消；旧到达/计时回调不成交，不影响新B。已提交后退出不能退款/重复成交。仅关显示不应伪装成取消业务；页面关闭语义由实际原调用链决定。 |

原作源码位于research/code-study/managed/decompiled/HotUpdate/Zombie：BuildingHeroStateBuyEquipment.cs、BuildingHeroStateBuyEquipmentWait.cs、BuildingHeroAI.cs、BuildingHero.cs、ForgeProxy.cs；本批已读实际方法，不只列索引。目标已读BlacksmithSystem.OnAction/OnCancel/CloseBlacksmith、BlacksmithEntity.Execute/Sell、HomeVillageEntity、ActorEntity.Update/FollowRoute/Destroy、ActorShape.Bind/Refresh/Unbind、HomeRuntime.Ready/Unload、HomeVillageRuntime、HomeTaxRuntime、HomeScene.CalculateActorRoute/CalculateTaxRoute。冻结后逐方法读取新增购买owner/实际重载和卸载路径，更新此表，不用计划代替审查。

共享学习漂移本次仍stale，559文件/196changed，原输出source-drift.json；不刷新基线。适用AGENTS、miniwow-project、development-rules/AUTHOR-STYLE、development SYSTEMS/FRAMEWORK及Actor/Home开发和独立acceptance技能已读。Actor/Home通用模板无关运营大厅项按本次实际范围not-applicable，不安装其他系统。

## 样本、观察点及判定

| ID | 最小实际动作/参数 | 必须看到/经济不变量 | 原始证据 |
|---|---|---|---|
| S01 | 新保护当前档，原4-4 110004→139 | 点击仅预约；真实139从其实际原位置走完整路径到Point_60002；气泡/面向/飞币/0.5秒后一次原子成交，任务才更新 | 原生射线、逐真实帧trace、开始/到达/提交/清理截图、分段录像、完整typed与账本 |
| S02 | S01真实后按顺序110003→133 | 独立Actor/路径/价格/实例；不动139钱包或装备；相同机制无需任务ID分支 | 两组实际起点/角点/终点/钱包/计数及收据 |
| C01 | 139走途中真实部署/集结/Return抢占取消；随后同件正常新预约 | 原货架/钱包/装备/sold/revenue/任务不变；泡/路线/计时释放；新B正常，无旧A迟到提交；不将确认页Cancel误当取消已预约订单 | actual takeover pointer、原owner生命周期、A/B实例和经济快照 |
| C02 | 到达后0<等待<0.5秒真实部署/集结/Return抢占取消 | 无成交；飞币/泡最终自然清理，任何迟到0.5秒回调无经济影响 | 单帧真实时钟/原owner elapsed，取消前后trace；必要测试只暂停Editor观察，不改业务时钟 |
| C03 | 已成交后再取消/重开/重复确认 | 不退款、不第二次扣费/增加sold/奖励/任务，已移交实例唯一 | 完整提交边界/重复/退出与恢复 |
| R01 | 走路时正常Return→Login→完整Stop/Play，原输入新保护另存 | 未提交的预约按本批明确恢复/取消语义处理，不能提前成交或复活旧owner；经济原值 | 本次typed/native、Runtime退役0、当前endpoint、重启后读数 |
| R02 | 成交后正常Return及完整重启 | 货架/装备/本人钱包/铁匠待收/sold/任务保留一次，显示重建无重复 | durable JSON逐值比较；数组按ID，不用内存浮点顺序伪报错 |
| D01 | 仅隐藏/禁用139 Shape；按真实调度重建显示 | Actor逻辑/阶段不依赖显示；显示恢复对应同一实际Actor，不重置位置/时间/经济 | 明确declared rendering boundary，不能替代自然来源；隐藏操作不得顺便warp或加钱 |
| Q01 | 同一装备重复确认/另一个英雄请求；同英雄两装备/同件两英雄 | 不重复预约或串收据；一个实例只移交一次，旧A→新B不相互影响 | 实际请求边界/ID与拒绝不变量，禁止靠按钮灰掉代替实体校验 |
| Q02 | 购买英雄与探索/税点/医院/集结竞争 | 同Actor同时只有当前合法路线owner；原回村/交税前置不跳过；取消或让位后恢复真实调度，净收益与税不重发 | 原业务/路径实际同时可达再执行；不可制造已归税或当成导航专项通过 |
| E01 | 当前档派生声明边界：不足/无货架/不兼容/到达前状态改变 | 不扣费/装备/计数；到达时重校验失败则释放预约/表现，未吞异常、无“已售出”假反馈 | 明确fixture来源新保护副本/变更字段；不将该fixture签合法来源 |
| U01 | 1080×1920 MatchWidth0完整链；1920/2400与安全区主要点击，2160/2340几何按影响 | 页面/气泡/飞币/柜台主画面有实际走帧，新增表现不挡真实按钮；原资源/字体不静默替代 | 原PNG/帧manifest/真实时间戳，scan atlas+txt全读，疑点才inspect |
| L01 | 途中Return/系统停用/加载故障、显示迟到/计时迟到 | owner与资源最后自然归基线，原Play立即Console；新B实例/经济不受A影响，Stopped/无残存backup | 实际注册/退役/加载map，预期注入Console与正常恢复分开 |
| A01 | code/architecture/Unity编译/手工职责review/引用各自核对 | 无重复loader/导航/存档/生命周期镜像；原生Point/tips/气泡/coin资源绑定可解析 | 记录当前规则/hash与实际覆盖；Inspector目视不可用就如实限制，API不冒充目视 |

不为完成上表重开六章、重跑旧33项或改任务数据库。先收齐可达缺陷交M集中修复，冻结新候选后仅按实际影响复验。边界输入来自本批当前档副本或本批真实链检查点，分明标注；每个新测试批次前重新捕获当时最新用户档，不能固定本次某个早期目录作为未来恢复源。

## 工具与证据纪律

### 本次已读实际契约（尚未冻结）

当前用户保护输入为`client/Library/GameCLI/EquipmentPurchase/20261207-current-user-protected`，2026-12-07T02:06:59Z捕获，原Play为true；正常Return后的typed SHA256为`4d6970b59c764502f40cf801b8fc9301103560e8d5f1ffe9319ed65cdad5d8bc`。当前chapter4，60434/60435 active0；货架实际已有`instanceId=1,recipeId=110004`，139及133的本人钱包各500072；材料铜18/微光20。首条链复用instance1，不重新制造。此为当前准备依据；执行前仍重新捕获当时最新用户状态，不把本目录固定为未来恢复源。

`BlacksmithEntity.CapturePurchases()`只读克隆`purchaseId/equipmentId/heroId/recipeId/price/committed`；预约仅保存在该实体`orders`，`HasPurchase(heroId)`包含成交后原2秒等待。冻结观察路径为`runtime.village.purchase`，真实`routes[heroId]`的字段为`purchaseId/actorId/destination/arrived/arrivedSeconds`。订单按实际shelf instance冻结，禁止把英雄ID或recipeId当订单ID。`HomeVillageEntity.CompleteEquipmentPurchase`先复核并Commit完整村庄候选，再MarkPurchaseCommitted，随后运行时发`BlacksmithPurchaseFinished`；R核本字段与账本同帧，不额外安装成交回调或取消代次。

后续来源纠正：原`BuildingHero.cs:18/841`实际基础速度是3.2，`MoveTo`倍率≥1.5使用run、动画Speed=倍率/1.5，MoveFinish/StopMove恢复idle/1。候选01/02用旧TownActor速度4×倍率，不得把“倍率3/3.5正确”冒称原实际9.6/11.2正确。最终动作候选应由同一ActorEntity权威路线承载显式原动作基础速度与倍率，保留其他默认动作/玩家原速度；Shape只读该状态刷新实际Spine动画与倍率。R外部观察器现在同时记录真实Actor.moveSpeed、configuredBaseSpeed、绑定Shape的SkeletonAnimation.timeScale、AnimationState.TimeScale、GetCurrent(0).TimeScale/Animation.Name/TrackTime及renderer。已读目标Spine实际源码重载及乘法含义，不从位移或枚举反推动画通过。

候选02 TaxRoute已增加真实arrived bool：第一次实际Waiting/端点只置arrived，后续实际elapsed才计入arrivedSeconds。新购物order.purchaseId触发同一receipt Tax3.5一次重新装路并清0.5时钟。诊断ArmArrivalPause只读这两个实际字段，在0.1/0.3等窗口一次暂停Editor供边界动作观察；不手推Actor.Update、不改route/计时器。窗口因真实大帧错过时明确windowMissed，不用外部镜像钟补造。观察器同时读实际dispatch owner routes、dispatchId/phase、stamina/counts及税条目，以比较真实Returning路线不被购物重装和Recalling一次入口恢复。

普通关闭交易页保留订单；正常会话退役/停用清空临时订单；实际部署或集结取消涉及英雄订单。探索新增`Recalling=7`是购买抢占尚未完成事件的实际返程状态，不能增加事件完成/耗材，原ExplorePoint实际3.5倍走向传送点，Home后先真实交税、再走柜台、到达后0.5秒提交、后2秒动作等待。Returning已有路线应正常走完，不能提前换成Home或柜台；中途医院/旅店或后来出现的税必须由实际现有owner接续，不能用一张“已到柜台”截图替代竞争检查。

当前实际`HomeEquipmentPurchaseView`通过`visuals[heroId]`读root/bubble/coins/money及冻结start/end，`results[heroId]`读原属性反馈与装备泡的真实实例/elapsed；只投影运行时传入的真实arrivedSeconds。观察器递归先保留scalar/Unity句柄再限制复合深度，保证routes里的arrivedSeconds不是被诊断截断的null。外部`audit_trace.py`要求预约前基线、真实Walking/Waiting端点、原0.5秒前窗口、首次变更同帧完整转账和committed、原2秒退役及可选6秒表现清理；缺帧/缺owner/混入其他交易均拒绝给通过结果。该审计仍只覆盖真实字段/账本，不替代用户档来源、资源映射、审片或完整用例签收。

外部观察器仅编译到client/Library，源码在本acceptance目录；采样实际HomeVillage私有state的轻量只读投影、HomeEntity实际Actor、ActorShape绑定、原柜台Transform/路径、真实购买owner字段和既有UI实例，禁止直接调用Sell/ExecuteBlacksmith、写state/PlayerPrefs、改position或手推Update。真实指针工具须保存顶层raycast与实际受理，接受未知时不重试业务意图。每帧trace以真实frame/time和购买owner的实际阶段/等待字段为准；没有实际字段证据就保持incomplete，不能靠外部镜像计时“证明”0.5秒。

旧通用经济oracle可复用作为提交前后账本校验，不能证明走柜台或时点。录制沿既有GameView帧源/真实时间戳/逐帧SHA；审片按analyze-video先scan并读取每张atlas及txt，仅inspect疑点，不预提全帧。尺寸正确时不重复AddCustomSize；CLI子进程使用既有UNITYCLI_REQUEST_TIMEOUT_SECONDS=180，domain后只重试只读桥，不重发购买/取消/领奖。

执行前冻结：manifest及SHA、代码/Excel/资源/GUID、Point_60002/tips绑定、原气泡/BuyAnimIcon/MoneyFloat资源映射、购买owner/事件契约、M编译/静态检查。独占期间M不导表/导入/制作/编译；R不修产品。任何工具失败保留原业务实际结果，精确续未完成动作或离线审计，不重放已成交。

结束顺序沿既有正常Return→Runtime0/Login→安全停用→持久化/缓存恢复→原本次typed Restore/Fingerprint→Stop→完整native namespace逐值相等/双hash/无活动backup。当前恢复结果不足时优先恢复，不继续测试；不能拿测试续档或历史S0覆盖用户新进度。

## 历史结果的适用范围

前批tools/dungeon-tax-batch/acceptance/REPORT.md、四SUMMARY、FINAL05-INDEPENDENT-RESULT与所有原始录像/账本按原字节保留。其唯一新档前六章、合法英雄/材料、装备结果、逐人资金/税守恒、固定随机隔离等历史事实仍可追溯；**其中BlacksmithSystem.OnAction在确认即ExecuteBlacksmith(Sell)的简化流程不再视为符合原作，本次真实购买流程验收将替代其铁匠UI/运动/成交时点与取消范围**，不得用旧“经济已变”截图或旧六章完成证明新走路流程通过。

本批最终交付列新候选SHA、两实际英雄/装备/路径参数、预约/到达/原0.5秒/提交各时间、原账本与唯一实例/收据、取消/退出/重启/竞争结果、原作依据/必要本地差异、资源/源码/Excel哈希、动态scan索引、原Console与最新用户档完整恢复。未跑、缺绑定、不可达前置或原字段未读都标incomplete，不提前签收。
