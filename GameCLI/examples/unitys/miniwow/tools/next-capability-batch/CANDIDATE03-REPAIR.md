# 候选03集中退修契约

M已在R明确移交并确认7值精确恢复/Stop/无活动备份后集中合入，现已冻结候选03并重新移交R独占。候选02 SHA256 `c55ff357a5b3bbc4c7e1e1b9fb71e30a90c27ceb2ffe1e732360ecef0fa87996`；本次只合入以下最小补丁，不改产品经济规则。

|缺陷/补丁|SHA256|精确范围与复验|
|---|---|---|
|A04，a/settlement-issued-task.patch|78a435cf13d3234d454984aefa14d5e169ab0e97ee5a2cd79aca62663c015183|BattleEntrySystem.OnFinished从实际GetTasks集合查询当前教程任务。GetTask直接索引尚未派发任务是调用方错误；原ShowOutcome已经支持null，无需改TaskCollection或临时Dispatch。保留CaptureFinishedReport、SettleFight、ReportPassed及重复收据。新候选从真实负局后的typed原字节继续，实际均衡部署并验证101003/4的胜/负结算、无未来任务及通关隔离。|
|B05，b/skill-anchor.patch|a4a1ef81c034be71953b214c63b37b5f1f2b994bcfb4400bb9cf9bc856a925b4|制作克隆循环补对应frame的anchorMin/Max；现有预制由原worker的skill-layout-dry-run/install局部修改SkillIcon1/2，保GUID/fileID/Metadata/父子顺序/锁Shade。再dry-run应无变化。R复验138新页/未确认重启页、两端点/安全区、第二显示参数、真实关闭及自然资源清理后原Play Console。|
|B04，b/recruit-reward-request.patch|282886a94bfaa7f5ca05cb76f0170923fb4833ae9c04bf088bd7338b104d22f6|新增请求移到主UIRecruit.cs并统一为ReqRecruitCloseHeroReward，仅同类型声明、Send、Subscribe、处理参数四处更名。载荷/handler/save schema不变，B反向移回/更名可逐字还原；R工具无旧名引用。此补丁取代旧ui-request-location.patch，不重复应用。R在B05真实Close中覆盖新路由。|

M合入后执行全工程当前代码/架构检查、Unity编译/Console；正式资产只经UnityCLI/PrefabUtility。未变Excel/export/规则/资源保持原哈希，不因修复重导表或整页重建。冻结新manifest并提供候选02→03逐文件差异、原生两RectTransform序列化差异及请求路由等价证据后移交R。原已通过事务/自然前缀及未变机制只能由R按精确差异确认复用；不机械重跑首三章、多人33项或B事务12项。

## 已执行的集成结果

- 候选03 manifest：`client/Library/GameCLI/MultiPartyBattle/next-capability-candidate-03/manifest.json`，6225文件，SHA256 `d8e7afe9f69d3df1101142813893a5a8e6df9d166a2b70cc0c74c0f338b9b36a`。
- [candidate02-to03.json](candidate02-to03.json)：精确6文件变更、无增删；除表内三个运行时/请求源文件和BattleEntrySystem、Editor工具、目标prefab之外无改动，源表/导出/其余资源及GUID均与02相同。`audit_candidate03.py`只读当前prefab，在内存反推两RectTransform旧字段后得到候选02完全相同SHA，证明无其他序列化字段、fileID、Metadata、层级或对象改动；没有写入/手改Unity YAML。
- 原生worker依次skill-layout-dry-run/install/dry-run：预检/保存恰两icon，原GUID `f1d0c7a089b43464a9e69b7088154042`；末次changes为空。各原始结果通过editor_request保留在Library integration归档，末次结果仍在hero-reward-setup-result.json。
- 全工程`code-candidate03.json`与`architecture-candidate03.json`均passed，规则及排除/静态限制保留；Unity编译`integration/20261206-105921-600219.json`，保存`20261206-110040-668229.json`，Console0 `20261206-110041-172375.json`。
- R动态复验仍在进行，不因编译或字节差异审计提前关闭A04/B05。

R继续保留全部原失败与工具无效运行。旧MiniwowBattlePartyAudit.AuditRewards把图库数量固定等于2个原卡槽的判据已过期，图库扩到4不代表有4个可见卡槽；R独立修外部审计工具，仍核卡槽/父子归属/可见性/金额/原图映射，不改产品、不删除验证要求。

自然章节仍停60330；C未决方案、138个人收益来源与MW-061/028/029/031完整定义不受本次退修改变。最终原档仍按本轮最新捕获7值逐项恢复，不以任何自然测试续档覆盖用户原档。

## 候选04追加：首次派发的已存进度投影

R在03的`20261206-113135-party-dispatch-observation`使用真实101003集结记录、仅声明章界任务前置，实际手领60435触发AdvanceCompletedChapter。60543同Play仍Active/progress0，完整重启才Completed；原Play/重启/Stop Console0，原村庄集结收据未改。该项是功能遗漏，不能用重启后的完成掩盖同Play失败。

R明确交回03并恢复7值后，M合入`a/progress-replay.patch`（SHA256 `bebfccd3133d67e1314e1e015b245836f2804683197a1f131230b5d7354ca51c`），仅将原部署观察扩为共用ReportProgress，HomeReady/TaskChanged/VillageChanged同入口读取一个快照；历史通关/集结不依赖当前部署有效，原TaskEntity绝对值门槛保证幂等。A的11/11摘取方法验证有明确stub边界，不代R动态。

候选04同6225文件，manifest SHA256 `ccd2ea655262e1df631048d65612786196f871aee8c99278df6534c411d9b727`。[candidate03-to04.json](candidate03-to04.json)精确仅BattleEntrySystem.cs变更，`a49d801dc0dfaf9ae9c2f862f2659117aa94c7824ea131f988c211f6a6a80f00`→`2569b067bfe5bfaa96e503ce596509add9d4c4e9f1067e7461296a85445eb7db`，无新增/删除、配置或资源变化，A04修复保留。

全工程code-candidate04.json与architecture-candidate04.json均passed；Unity编译`integration/20261206-113814-875448.json`、保存`20261206-114006-310977.json`、Console0 `20261206-114006-814587.json`。development新漂移记录仍stale/559/196，未刷新基线；git diff --check通过。R已接04独占复验，M不动正式工程，最终独立结论另见验收报告。

## 候选05追加：房间原关卡名称

R实际审片发现101003/101004房间仍显示1.山脚；原UIGroupBattleCom.Init从battleData.battleId查BattleName，而目标ShowLane固定TEXT_FIGHT_STAGE。已在R完成04并明确交回、停止且恢复7值后，合入`a/room-stage-title.patch`（SHA256 `81eccc4c673ae9befb1d814187da30fcc808ae20f0330ded29507bb2695363d3`）。只由FightRuntime.OpenRooms唯一调用传冻结report.stageId，UIFight.ShowLane接该参数并按原NameTextID取名称，未读当前入口选择，未加业务状态或改配置/资源/Metadata。

候选05 manifest同6225文件，SHA256 `88cf811791cf0d308dedf3128b9e79ed94f515ff0ec810df18a150f4cbd7c197`。[candidate04-to05.json](candidate04-to05.json)仅上述两文件；A的`room-stage-title/unchanged-methods.json`证明22个报告接入/播放/结算/卸载/UI方法原CRLF字节相同，完整文件只发生文档、签名、标题赋值和唯一调用四处允许替换。五份真实旧/新报告CapturePlayback开发检查保留原stageId和源文件，不新增默认ID；不代R独立验收。

全工程code-candidate05.json与architecture-candidate05.json均passed。第一次CLI compile请求返回operation canceled（`integration/20261206-122555-934749.json`），未计通过；保留原始记录并确认Stopped/Console0后，第二次Unity编译`20261206-122733-148642.json`明确成功。保存`20261206-123027-315646.json`、Console0 `20261206-123027-714800.json`。快照进程最初仍在运行，过早读取manifest的工具错误未计候选；进程完成后只读diff确认2文件/无增删。R已接05独占做标题及剩余A/B播放/边界，M后续只文档/证据/数据库事实，不动正式工程。
