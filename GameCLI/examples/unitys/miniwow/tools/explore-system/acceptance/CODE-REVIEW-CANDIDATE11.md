# Candidate11 独立代码、职责及来源补充审阅

结论：candidate11 在本报告与保留的08/09/10报告合并覆盖的 C01、C03、C04、C05 静态范围通过。D08当前源码及最终文档未发现尚未关闭的确定规范或职责缺陷。本签字不代替功能、原过程UI、运行生命周期、C02程序集身份或用户档恢复验收。

审阅者 `code_review`，2026-12-10。未参与产品实现，未修改产品、Excel、用户档或数据库，未操作Unity；缺陷只退开发。10原报告保持原字节。辅助Python验收脚本的准备、AST/help检查不计入本候选运行通过项。

## 候选及精确复用

- 清单 `client/Library/GameCLI/ExploreSystem/candidate11/manifest.json`：8083项，SHA256 `33af0b3a6508ed64d66d9f245c8895b3d2fb983bf230ab2c184cbb65ef870b52`，独立逐文件活hash零漂移。policy按不可变快照及logicalSource归一读取。
- 相对10八项差分：一份运行时源ExploreEntity.Dispatch；新纳入冻结的两个实际已读原研究文件ExploreSystem/LevelProxy；CONTRACTS、MECHANISMS、freeze_candidate；两份后继policy快照。没有新增业务字段、配置或原生资源变化。研究文件新入清单不称本轮新反编译实现。
- 继续覆盖09/10列明的91个手写源、14个Editor集合；此次完整重新阅读Dispatch源及必要调用方、原方法。没有Editor代码差分，不重复宣称全Editor自动规则检查。不是全仓库全源逐行审计。
- 原总审阅基准仍为 `40fee36d6a7340090c87e73131bb65eb3369f5b2`，六项初始dirty规划边界沿08。冻结记录的当前HEAD `c5ed8332e896dcb7243823b832fb0f9b01204de4` 不用作缩减已审变更范围的新起点。
- 10的D07云时钟/目标材质输入适配、09的D05/D06根与同页刷新/固定格恢复、08的唯一HP/医院旧单位/Freeze v3/Graveyard/attached/强型请求等未受改动的静态结论按SHA延续。原配置与导出未改，309项比对保留旧证据，不称11重跑。

专属原始证据：`client/Library/GameCLI/ExploreSystem/acceptance/code-review-r01/`。本次 `audit-candidate11.json`、`scope-candidate11.json`、`policy-candidate10-to11.diff`；D08实际阅读范围/SHA保留在 `d08-source-read-review-before-freeze.json`，六项源在冻结11后重新核对零差。08的actual-reference-reads及09/10补充索引继续保留，不以生成索引代替人工阅读。

## C01：检查原件与人工规范

|检查|实际读取结果及局限|
|---|---|
|code-candidate11|passed；273 sources，逐sourceSHA零差。10个review提示与10逐对象相同，沿08逐项人工判定；不称零提示。|
|architecture-candidate11|passed；327 sources、13系统，逐sourceSHA零差。不覆盖任意反射、动态派发或真实Unity程序集运行。|
|本次人工规范|现有seed赋值进入既有接受分支，无新成员/字段/命名/常量机制；新代码行未超120列。Entity保存业务事务，System仍编排、VM仍显示，不把随机输入放UI或资源层。|
|compile-candidate11|原件completed、waited=true、isCompiling=false，响应UTC09:16:43.4874466。原件没有sourceSHA，不以此独立签C02/程序集对应。|
|console-candidate11|原件UTC09:17:12.4623736，error0。只是该时刻记录，不表示本审阅者运行过产品或覆盖全部动态分支。|

四份检查原字节与SHA均已独立复制到专属证据目录。本次不以root的pre-R汇总代替逐项源码hash核对。

## C03/C04：D08 新旅程接受边界

实际读 `NeedsDispatchUpdate`、`AdvanceDispatches`、`ArriveDispatch`、`RecallForPurchase`、`Eligible`、`InitialPower/AvailablePower`、`BeginMapMove/BeginMapReturn`、地图捕获与插值；读取 `HomeVillageEntity.AdvanceDispatches/ArriveDispatch` 的真实Needs→Snapshot→Advance→Commit以及 `ExploreSystem.UpdateExplore` 的paused/忙碌输入。最终Dispatch源SHA为 `367732e518f580c0607832a95b1ee83214440353cf932d86a388aed07b57aa66`。

seed原先只在派遣对象首次创建时生成，后续新旅程sequence回0会永久重放该英雄首轮流。当前seed生成在同一既有新Departing受理分支，与新dispatchId和sequence0提交，位于RequiredTask、paused/away、忙碌与健康/服务资格、Home阶段、最多6名及正power检查之后。拒绝派遣不会为其抽seed；Needs预检也不抽seed。没有添加PRNG、seed挑值、特殊英雄/地区或改事件权重。

初次、普通回城、实际服务补能后、召回回城、暂停取消后重新受理的新出发，都由同一分支接受，不另建平行入口。暂停/召回取消旧意图时虽换GUID，取消分支本身不生成seed；解除paused会先Suspended→Home，符合资格时再真正接受新Departing，按新旅程生成seed。

同一在途dispatch、实际世界到达、Moving→Executing、既有事件执行结算、LeavingMap/Returning以及同ID读档/重挂不因此重采seed。既有System.Random(unchecked(seed + sequence++))仍在接受下一地图事件时使用；先递增后的sequence仍与hunting receiptId及执行eventReceipt一致，路径、配置事件、待扣power与完整冻结狩猎输入在原提交点保存。当前seed赋值不会重建旧hunting报告、旧路径、旧deadline或旧收据。

新seed沿既有Guid.GetHashCode机制自然采样，不承诺32位值永不碰撞、不同旅程每个事件必不同或已验证完整概率分布。不得为使验收结果不同而搜索或筛选seed。

## C05静态：原机制、文档纠正与政策

实际重读原 `ExploreHero.EnterExplore`、Moving.OnEnter/OnMoveFinish、Execute.OnEnter/OnExit及CreateMovingPath完整实现；读 `LevelProxy.RequestHeroArrive` 与Hunting/Fishing/HerbPicking/Mining四个完整Notice分支。原入图和每次执行结束请求下一响应，响应更新事件/延后结果；Moving每次重新Random.Range生成角度、距离和控制点。原客户端没有服务器事件抽奖源码，因此本地System.Random仍明确是目标离线规则，不宣称恢复原服务器RNG。

原ExploreSystem SHA `34b5b732f2e3b9444139bd8ef66f003f89f6055cd9969996f23e594a72d518e1`；LevelProxy SHA `782dcf801125e69a3a1b300b4e8f2b572f23f5d5156884a570c5ad2f0e2ddd85`。冻结作者仅显式增加这两个消耗源输入；研究漂移的stale结果沿旧证据保留，未刷新baseline。

本审阅退回了确定文档问题：初版误称暂停恢复不会进入新旅程分支。最终冻结CONTRACTS/MECHANISMS已实际重新读取并纠正为“同在途ID读档保seed；暂停取消后重新受理Departing取新seed；取消GUID本身不抽seed”。文档问题关闭，不要求为迎合旧文字修改正确取消代码。

实际比较11相对10的两份policy快照。项目Skill与workflow补充主Agent自主按目标/工作包/并行依赖/槽位/集成验收拆分；本轮既有明确职责和Unity串行独占符合该要求。媒体审查新增按独立批次新建、fork-none最小上下文交接规则；root/R已明确后续媒体批次按新规则执行。这是后继媒体职责要求，本报告不承担媒体签字，不把已读政策或M录像记录提升成UI通过。

## 未运行边界

M170326/M171254是开发者合法续档、两英雄本人用餐后新出发及Stop/Play观察，保留为开发证据；本审阅者未操作、未观看签署，也不将其代签为独立功能、云视觉、主/非主临床、81加速、生命周期或重启通过。实际新旅程随机输入变化、同在途冻结往返与一次结算仍由R对最终11实跑判断。

旧静态签字保留不冒签后继画面。最终三签中，本报告仅提供有范围的规范/职责静态签字；真实功能、原过程UI、C02程序集及最终完整用户档恢复分别由独立责任者出具。
