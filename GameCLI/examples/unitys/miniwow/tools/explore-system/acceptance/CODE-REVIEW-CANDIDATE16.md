# Candidate16 独立静态代码与职责审阅

结论：candidate16 的 C01、C03、C04、C05 静态增量通过，未发现本轮仍需退回的确定代码规范或职责缺陷。与 candidate15 已签且逐 SHA 保持的范围合并使用；本报告不签 C02 实际 CLR、真实移动/UI、完整合法循环或最终用户档恢复。D16 原失败与新候选运行复验应分别保留。

审阅者 `/root/code_review16`，2026-12-11（本地日期），独立于实现者与 Unity 操作者。本人未调用 Unity/CLI/Play、窗口、录屏、注册表或数据库；未修改产品、冻结源、规则或既有证据，仅新增本报告、配置报告与专属 Library 审计。

## 候选与精确复用范围

- manifest：`client/Library/GameCLI/ExploreSystem/candidate16/manifest.json`，8099 项，SHA256 `fb7e42bce77eb4be9902814644844c26a3d67208388ed451ae618b4b25cb81bf`。独立重算全部文件长度及 SHA，零漂移。34 政策当前源、冻结文本及 candidate15 logicalSource 均一致。
- candidate15 manifest 独立重算仍为 `1a9d3030f117417d768f1db3277a97f1418698f367330a30b03cac7a6c3e4711`。逻辑差分恰三项：`ExploreSystem.cs`、`HomeExploreDispatchRuntime.cs`、`tools/explore-system/MECHANISMS.md`；无增删文件，不把政策快照目录迁移算成业务变化。
- 本人读完整两份当前运行时源、精确15→16差分、相关 Home attachment 生命周期、Actor 实际更新/导航方法及实体到达事务。旧已审93份手写范围（含15个Editor）中恰上述两份改变，其余91份逐 SHA 保持；不声称本轮重读93份全部正文。
- 两份 `.before.cs.txt` 独立核 SHA 精确等于 candidate15，当前两份分别为 `ExploreSystem.cs: 6c8d9d36c610d089834778caa9bb33b85feb905660cc0ec0a3dd87d5f982f8a4`、`HomeExploreDispatchRuntime.cs: 725a4c6cc8bc86e85a73ae1dd1d47a4722b02c7f5f1f202ef5eeb491c366b43c`。
- 复用15正式代码报告 SHA `63a42465b16878fea4a9aab36aa5abedfcf990fc170e1415738d62b33a03c953`、正式配置报告 SHA `e3ffdcece8242f0405905882294875af99ba16894c871c162601613e07abe46e`。既有健康、圣所、历史战报和投影结论只按未变字节复用，不重签其未观察运行条件。

## C01：最终检查原件与人工边界

|原件（retired-route-repair16-development01）|独立核对|
|---|---|
|code-r03.json|passed；273源、44774行、5295成员均有文档；所有 source SHA 等于当前/冻结。policy `oathx-code/13`，规则SHA `0979e1f14c74ead55bda1e76f33f27a12fc348094dd4d95a56c18f6bc1822c0b` 等于当前规则表。|
|architecture-r03.json|passed；327源、13系统，所有 source SHA 等于当前/冻结；issues为空。|
|compile-r02.json|completed、waited=true、isCompiling=false，UTC `2026-12-10T18:27:52.1547406Z`；只核原记录，不推定实际CLR装载。|
|console-error-r02.json|UTC `18:28:27.0281715Z`，error总数0；仅该时刻原记录。|
|editor-after-compile.json|UTC `18:28:27.1071152Z`，Stopped、unpaused、无Playmode transition；不推定后续独占验收状态。|

code/architecture 原件 SHA 分别为 `90c51ff1170186c76b07257bbac93c080698a13c24d19b290c375b7bf78a98ea`、`08ca1d6658c61d1b7b42c8c79350f24248b6f5d2c3d2ac83d03436f991b70e24`。首轮缺 .NET8 的失败 stderr 仍保留；后续使用 `DOTNET_ROLL_FORWARD=Major` 的运行不能反写首轮。code-r02 的 OX010 缺空行失败原件仍保留，当前源码该位置已分组，最终r03按最终字节通过。

10条 reviewRequired 与15逐对象相同，且这些提示涉及文件均保持SHA。沿08正式报告逐条人工判断：配置缺资产有明确失败结果；UNITY_EDITOR/非Editor配置分支边界明确；Actor初始化拒绝非法外部输入；无随机事件/空地图格为正常拒绝或空态；建筑缺解锁集合返回未满足条件；未知发现消费者返回Invalid/Unsupported；角色集合及场景初始化拒绝必需数据缺失；有奖励无接收者返回MissingRewardReceiver。没有通过添加guard消除提示，不能称零提示。

新增事件属性与方法的 camelCase/PascalCase、英文XML、参数/返回注释、字段/公共/私有方法顺序、单声明、空行及120列已人工核对。273源规则扫描不代表所有Editor完整风格覆盖；本轮Editor无变化。架构报告保留源码符号分析、反射/接口/动态派发及默认预处理分支的覆盖限制。

## C03/C04：已有路线身份与真实到达

原D16是显式回放真实旧路由的元数据，在Explore停用/重装后、实际actor仍Moving且距新终点22.489时被接受；它是声明的拒绝夹具，不冒称自然异步回调。原 owner 对象在同一Home会话中继续存在，持久dispatchId/phase也可不变，因此旧 owner 检查本身不能辨别被Clear退休后重建的路线。

本次 `ExploreDispatchArrived.route` 仅携带原已存在的私有 `WorldRoute` 对象引用，生产者写入当前局部route。使用object保持原私有类型封装：消费者不转换、不读取/修改其成员，只由所属Runtime进行 `ReferenceEquals`。没有新建token对象、接口框架、路线仓库或存档字段；也没有把可变路线字段公开给其他系统。

消费顺序保持 ready Home owner → 无FightRuntime → 当前路线确认 → 原Entity事务。`IsCurrentArrival` 从原hero配置取得ActorID，要求现有routes项与事件引用相同、冻结dispatchId/phase相同、实际actor为Waiting且距原最终corner平方距离小于`.04`。发送和接受共用 `HasArrived`，不出现两个不同到达阈值。到达只是消费现有Actor事实，不在System/VM再算一份业务状态。

`ReleaseExploreRoutes` 原已调用 `dispatch.Clear(home)`；Clear原已停止自身路线并清空字典。重装后创建新的WorldRoute，即使owner及持久元数据相同，也不会与旧引用相等。正常FireEvent立即消费时，字典尚未执行生产者后面的Remove，当前引用可通过；完成后Remove，重复旧事件无当前项。原 `ExploreEntity.ArriveDispatch` 仍复核持久dispatch/phase，并由 `HomeVillageEntity.Snapshot/Commit` 提交，未被世界表现替代。

这是对当前已复现缺口的局部身份核对，复用了原取消/路由所有权；没有generation、额外deadline、ready镜像、平行dispatch真值、保存恢复修改或新的迟到请求追踪。原offset计数、owner生命周期、导航路径/速度及资源清理字节均不变。

## C05静态：原方法、目标框架与必要差异

实读原反编译 `BuildingHeroStateExplore.OnEnter/OnExit/OnBreak`：实际MoveTo先transfer再exit，完成回调才NewHero；退出/打断StopMove。实读 `BuildingHeroStateGotoTransfer.OnEnter/OnBreak`：实际目标与原速度，完成才FinishState。`BuildingHero.MoveTo/StopMove` 与实际移动体/MoveFinish说明：MoveTo替换当前路径/完成委托，StopMove关闭canMove，MoveFinish才调用委托；StopMove并不清空委托，不能把它写成“自动删除所有旧回调”。原 `BuildingGameMode.GetTransferHeroPos` 的15点低差异偏移仍由既有产品方法实现。

沿用机制是原实际世界导航完成后交接、退出停止该拥有者的移动。必要差异是当前产品使用ActorEntity逻辑位置与同步应用事件，新增在该事件边界验证原路线对象与真实完成事实；不复制原Proxy单例、GameObject.Find或Shape权威位置。正式setting第1行的exit(-41.97,35.3,6.18)、transfer(-30.78,35.3,7.68)、return速度3、原英雄速度3.2逐值未改。

实读reference及target实际 `XPluginUtility.FireEvent<T>(T): bool where T:IEvent`：直接转交manager/dispatcher，不走Post队列；因此必须在生产者Remove前立即消费。目标Subscribe实际具名void回调与原签名保持，未虚构bool重载。QueryEntity缺失抛异常的实际契约也已核对，没有为已就绪流程新增重复空值返回。RuntimeSystem的帧末装卸回调不表示世界路线完成。

本人再次执行源码漂移只读检查：stale，559项/196 changed，未刷新baseline。已审具体原方法/目标契约，不把库存清单当全文阅读；四份原Zombie来源与既有code-index SHA全部相符。

## 证据与未签范围

新证据位于 `client/Library/GameCLI/ExploreSystem/acceptance/static-review-candidate16-r01/`：`audit.json`、`summary.json`、两份精确diff、`actual-reads.json`、只读漂移stdout/stderr、`check-originals/`原字节副本及复现审计脚本。既有15报告、失败和保护证据未改写。

本报告不能由静态代码推定实际旧路线回放已拒绝。独立R应捕获实际旧WorldRoute引用，停用/重装后用该完整引用回放并核事务/资产无变；缺route的旧版载荷本身被拒绝不足以证明这一缺陷关闭。新候选自然departure/return、召回/竞争、UI像素与合法完整循环、实际CLR及最终用户原档精确恢复仍由对应运行证据签署；本报告不完成MW-066/MW-041，也不改变MW-032历史。
