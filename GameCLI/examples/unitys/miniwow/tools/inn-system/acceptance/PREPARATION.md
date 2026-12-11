# 独立验收准备与来源核对

2026-12-08，R `/root/inn_acceptance`。研究、查询及验收文档准备；随后仅按M明确独占移交执行用户保护并停止既有Play，见末节。未启动新Play、未编译、未导表或制作资源、未改用户业务档、未改产品代码、未变任务状态、未提交Git或访问原作线上服务。

## 当前状态与工具

- 实际基线HEAD `f6a811f6`，继承成长`7cf085de`。M负责工作区保全和集成；R的准备不覆盖现有成果。
- R独立执行 `tasks-db.mjs --get MW-064/MW-022/MW-032` 与 `--check`：MW-064 planned，定义SHA `53d86773552c6a6f2495a0ced01ef4581272036ef3b540cc11bfd7623162ce50`；MW-022 review，历史备注明确等待旅店专项视觉；MW-032 done。check 64项，missing/changed/dangling均空。此为查询时快照，之后以M实际状态为准。
- development源码漂移独立执行仍stale，559索引文件；没有 `--write`。只核本任务实际方法，不声称全源逐行审阅。
- 当前会话未暴露GameCLI/Unity MCP，现有正式CLI为 `client/Library/UnityCLI/UnityCLI.exe`（文件存在）。最初只查当前技能目录未找到unity-cli；M随后定位工程内 `client/LocalPackages/com.oathx.unitycli/unity-cli/SKILL.md` 及 `references/unity-cli-commands.md`，R已补读。实际运行仍核已安装CLI帮助/路由，不用旧报告推断新API。
- 复用 `growth-capability-batch/acceptance/run_growth.py` → `equipment-purchase/acceptance/run_current_chain.py` → `dungeon-tax-batch/acceptance/run_natural.py` 的真实射线、帧录制及正常恢复路径；原observer是否兼容新候选须在候选编译后独立重编译验证，旧DLL不作正式交付。
- 按M要求尚无Unity租约；不能提前实跑。冻结manifest、源码/Excel/资源哈希、正式编译/Console、自测及已知缺口齐备后再交R独占。

## 已实际阅读的方法与核对结论

原作路径均相对产品 `research/code-study/managed/decompiled/HotUpdate/Zombie/`，是反编译客户端，不是服务端权威实现。

|实际方法/调用及清理|核对结论/验收落点|
|---|---|
|BuildingHeroAI.SelectAction/Rest、BuildingHeroStateBase.GetPriority|缺能休息与探索并列候选，原Healing2/Rest3/Gather4/Transfer9/Tax20/Buy99/GotoHealing970/GotoRest1000/RestQueue1001/Explore1010；沿当前动作所有权集成，不另建通用AI。|
|BuildingHeroStateGotoRest.Check/OnEnter/OnBreak|stamina>0只60110引导例外；未入组先RestWaitPoint周边，入组转Rest；Break停移动。不能将例外泛化。|
|BuildingHeroStateRestQueue.OnEnter/OnExit/OnBreak|开放、容量、库存、本人钱；失败保留对应反馈。没有显式全局FIFO队列，因此验收等待/唤醒与身份，不虚构FIFO。|
|BuildingHeroStateRest.OnEnter/OnBreak|先IncreaseShopPeopleNum占位再真实走RestPoint，到达复核并StartUse；不足释放再GotoRest。Break只显式停移动，目标必须保证自己的预约释放不能照搬泄漏。|
|ConsumableProxy.AfterRequestData/OnDispose/StartUseConsumable/OnStartUseConsumable/OnFinishUseConsumable|按真实heroId恢复StartTime/EndTime，持久服务恢复timer；开始ACK存status、发HeroStart、增加店铺收入；结束更新本人stamina、释放名额/通知；Dispose停timer。目标单一HomeVillage事务替代ACK。|
|ConsumableProxy.GetGoodUseTime/GetGoodUseValue/GetGoodPrice/CheckGoodsNumAndPrice|原时间Time−CutCdSec；恢复尾对齐；价RoundToInt(base×(1+PricePct/100))。原CheckGoods预检基础价有缺口，目标最终价再验；六档修正为用户明确本地规则。|
|BuildingHero.HandleNotification的HeroStart/FinishUseConsumable、ConsumableNumChanged|开始Hotel隐藏模型，结束显示并在RestPoint偏移恢复、行动力飘字、SelectAction；结束/补货均重入等候检查，须互证身份及真实移动。|
|UIConsumableShopView.OnShow/OnHide/Refresh/RefreshDetail/OnRenderConsumable/OnRenderMaterial/OnClickMaterial/AddHero/RemoveHero/OnClickAutoCraftBtn|完整Goods列表、库存、价格和恢复/减时详情；按heroId独立实例/倒计时；关页只销毁UI资源；制作ACK后3秒进度及0.5秒原料飞行，是表现非二次经济提交。|
|UIConsumableHero.SetHero/OnUpdate|本人BodyIcon和Start/End倒计时；0秒须按目标UI避免除零/负值，不擅改业务时长。|
|目标InnEntity.Execute、InnSystem.ReportProgress/UpdateMeals/Execute、HomeVillageEntity.ExecuteInn/Snapshot/Commit|基线仅主heroGold/energyPercent/innRestEndTicks且首商品，全局innCrafts只发首商品；这是待修缺口，不能用旧验收代替。持久Owner继续HomeVillage单提交，Inn编排，不由VM保存服务。|
|目标ExploreDispatchRules.InitialPower/AvailablePower/AdvanceDispatches|主英雄energyPercent→capacity下取整；非主英雄使用已有dispatch.stamina。实际恢复必须写入相同值，不重建dispatch初始化。|
|参考development ShopEntity.ConfirmPurchase|确认时就地复核库存/余额、清选择再提交的机制可沿用；不能把即时商品确认用于替代真实到店付款流程。|
|目标RuntimeSystem.LoadSystem/UnloadSystem、XEventDispatcher.Load(Type)/Load<T>/Unload(Type)/Unload<T>|目标Load已Active，RuntimeSystem.Active重复激活保护；帧末完成不代表资源就绪。卸载会Detive并延后移除，按现有事件管理。|
|目标UIWidget.Ref/Bind/Unref，UISystem.OpenWidget<T>/TryGetWidget/CloseWidget数组重载|Widget拥有VM/Metadata，Ref建立绑定再Bind；页面查询用currents，关闭数组只发出调用，不等于动画完成。新业务不再维护重复加载取消代次。|

规范已读：根/产品AGENTS、Miniwow项目SKILL及runtime-conventions；用户列明计划/路线/独立依赖审查/Inn旧记录/成长/购装/税金交付；development-rules、development README/SYSTEMS/FRAMEWORK/CONFIGURATION/AUTHOR-STYLE、Oathx索引/Core/Entity/Widget/Widget-extension/Home与Actor开发；新建Inn acceptance技能；analyze-video全文。审视频用quick/ui-motion，先scan聚合图+索引，再inspect有直接疑点区间，不先导出全片帧。

## 合法输入已独立核SHA

NEXT-INPUTS五条文件均存在，bytes/SHA全部匹配。优先同一起源 `original-legal-start`（SHA b2373e00a48897b89fed51726c7cd239ead2fcc9ad7dd9b6e1f97e06fbd7d425）用于整条主/非主英雄循环：旅店等级1、村庄3容量7、鱼77011×48、主125行动力60%、129/133既有dispatch stamina0、本人钱包分别500087/500031；主本人499922、旅店收入51、食物0。不是给测试补币/补鱼，原收据来源保留。

自然绿色后继（SHA 57e7d1eac0f0fbf719fef14bb8518408ec8366a4256cfdcf8158d6858304fb82）也有效：鱼50，主能量80%、129/133仍0；可复用其已交付来源，不能拼成从零连续六章或同档两把绿武。

旧dispatch耗尽输入能证明恢复现有消费者，但最终必需再实测至少一轮新的真实耗能→回城→本人用餐→再出发；仅载入0体力就恢复不替代这一链。容量专项如需第4名同步等候，优先当前合法部署7人中真实消费者；未来状态/高等级食材只能声明夹具，不声称自然地区取得。鱼不挑seed，个人金币只用原真实来源。

## 保护、恢复与证据门禁

1. 开跑前重新检查Stopped/transition flags；如用户已在Play，先捕获live typed，再按正常Return完成停用/持久化，不能粗Stop丢最新缓存。捕获该时刻完整原生注册表namespace（按项目Company=GameCLI/Product=Miniwow），保留所有项及name/type/value，不只旧三业务key。
2. 本次typed与完整native两份独立备份，记录UTC/北京时间、身份、SID、文件bytes/SHA和规范化值hash；创建后再次读native确认稳定。测试检查点/夹具单列目录。既有`protect.py`只保护历史固定三项，不足以单独满足完整namespace，必须与现有runner的full-native保护配合。
3. 每次换档/重启先短检实体实际加载的输入、页面/动画走帧、视口/安全区、真实最上层射线；无效操作保留不计产品通过。不得用历史用户保护文件覆盖这次更新。
4. 结束先正常Return/系统停用和缓存持久化，结束录像，恢复本次typed及其余native值；Stop后完整namespace逐项比对名称/类型/值，并核typed相等、双副本hash、无activeBackup与Stopped/unpaused。启动失败恢复沿现有runner的unstaged cleanup，不能因工具异常跳过恢复。
5. 原始CLI、trace、录屏、聚合图及测试存档留忽略Library，正式报告给路径/hash索引；视频只能证明可见过程，事务/收据/清理由实体和账本另验。静态code/architecture、Unity编译与Console及人工职责/资源释放分别签。

目前阻塞仅为正常待交付：新候选/接口/正式编译和正式R实跑独占尚未移交，没有运行失败或产品缺陷结论。全部机制验收见 [MATRIX](MATRIX.md)。旧MW-022四任务单独按定义和旧历史证据加当前影响复验判断，不等同MW-064。

## 本次开工用户保护（北京时间11:07）

M确认Editor正在Play，并显式移交R保护独占；M的主Assets写入发生在这次保护完成后。保护前A曾短暂新增`HomeInnRuntime.cs`后移至tools，A未发Unity命令；不能据此声称保护先于任何Assets写入，自动导入是否已发生没有独立证据。执行 [protect_current_user.py](protect_current_user.py)，先双备份live typed、完整native和runtime状态。实际无GamePlugin、runtime registered0/instances空、Login不存在，因此正常Return报`GamePlugin`字典缺键；原始错误保留，没有启动插件。确认runtime仍空后Stop；这是保护工具环境分支，不是旅店验收或产品通过。

唯一完整保护源：`client/Library/GameCLI/InnSystem/20261208-030725Z-current-user-protected/protection.json`；镜像同InnSystem下`protection-mirror/20261208-030725Z-current-user-protected/`。完整native7项，live至Stopped名称/类型/值零变化，typed与stopped native逐值相同。完整namespace规范化SHA `a653acdb0d3d6956ae4b9b879275261cb99a6e76880a0d768e8e85bb2bc9e6ca`。原始CLI、两份typed/native、三key兼容归档及hash、capture-summary在该目录。前两次保护工具诊断目录030600/030712仅保留失败史，不是恢复源。

停止状态03:07:26Z（北京时间11:07:26）：isPlaying=false、isPaused=false、isPlayingOrWillChangePlaymode=false。已回报M交还Unity；之后若用户实际更改进度，必须重新保护，不能继续用此历史保护覆盖新值。当前工作没有做旅店实跑，矩阵仍全待验。
