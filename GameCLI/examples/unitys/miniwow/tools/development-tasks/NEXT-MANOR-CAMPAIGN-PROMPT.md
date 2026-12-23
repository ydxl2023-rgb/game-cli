# 第四批第三步 · MW-049 领地战役

复制下方完整代码块到新的 Miniwow 开发会话。

```text
继续 Miniwow 工程开发，执行第四批第三步，完成 MW-049 的领地战役（ManorWar / Campaign）系统，同步接通第 28 章第 11 项 62811。直接完成开发、正式配置、原生资源制作、集成、独立整体验收、集中修复和数据库回读。常规技术决策自主处理，不等计划审批。只做战役及其必要接入，复用已有采集与秘境证据，不开发领地抢夺、助威或其他完整玩法，不执行 MW-056 整批配表。完成后停止。

一、工程和开工核查

根目录 D:/sv_client/game-cli/GameCLI，产品 examples/unitys/miniwow，唯一 Unity 工程为产品下 client。使用最新 pwsh.exe。先读根及产品 AGENTS.md、产品 skills/miniwow-project/SKILL.md、根 skills/oathx/development-rules/SKILL.md、skills/oathx/references/development/README.md 及相关 CONFIGURATION、SYSTEMS、FRAMEWORK 章节和适用模块开发、验收技能。Unity 实现前运行源码漂移检查，实际阅读参考方法、目标框架重载、调用方、失败、取消和清理路径。过期结论先核变化，不直接刷新基线。

实读产品 tools/development-tasks/ 下 DEVELOPMENT-WORKFLOW.md 全文，特别是 2026-12-16 用户确认的章节快测、基础系统与章节入口同步交付规则，以及 README.md、SYSTEM-DEVELOPMENT-ROADMAP.md、CHAPTER-CAPABILITY-PLAN.md、chapter-task-capabilities.csv。用 tasks-db.mjs --check、--ready、--get 查询 MW-049、048、050、056、060、068、076 的完整定义、依赖、进度、现有轮次和已批准差异。核 HEAD、用户修改、Unity 操作者和当前正式止点，保护既有成果。

规划时 HEAD 0d62b467。MW-048 已 done，MW-049 已 in_progress，因此不会列在只筛 planned 的 --ready 中。路线图要求采集、秘境和战役分别留证，当前执行战役部分。读 tools/manor-resource-system/ 下 DELIVERY、ROUNDS、CHAPTER、CONTRACT、VISUAL，tools/manor-mystic-realm/ 下 DELIVERY、ROUNDS、CHAPTER、CONTRACT、TABLES、UI 及独立结论。核 tools/continuous-01-14/INPUT.md、tools/task-dialogue-guide-foundation/ 的引导、矩阵、保存和延期记录及战斗、英雄、装备、圣印、祝福、经济与背包交付。保留采集和秘境的原始结论与已用轮次。秘境转场露底、部署卡立绘加载等历史边界按影响核查，不借本次重跑旧单。

二、原作资料与本地产品规则

主 Agent、各实施者和独立验收者按职责分别实际阅读 research/code-study/managed/decompiled/HotUpdate/Zombie/ 下 ManorWarProxy.cs、ManorWarBattleController.cs、ManorWarBattleGameMode.cs、UIManorMainView.cs、UIManorWarLevelMainView.cs、UIManorWarLevelPartyView.cs、UIManorWarLevelAdjustView.cs、UIManorWarLevelConfirmChallengeView.cs、UIManorWarBattleView.cs、UIManorWarBattleEndView.cs、UIManorWarLevelReportView.cs。核实际调用、zfoocs 的 ManorBattle 请求响应、通知与 Meta，以及 HeroProxy、ManorProxy、TaskProxy、GuideManager、技能、属性、背包和资源清理。区分领地战役、秘境、采集、抢夺、其他世界战斗和普通集结，不能混用胜负、费用、收据或任务观察。

实读 research/config-study/tables/ 下 tbmanorbattle、tbmanorglobal、tbmanorlv、tbmanorfunction、tbfeatureunlock、tbglobal、tbchaptertask、tbtask、tbtaskunlock、tbguidetask、tbguidetrigger、tbitem、tbattribute、tblanguage 及真实引用表。核原版 FairyGUI Main、Manor、ManorWarLevel、战斗与报告页面、图集、地图、模型、技能特效、动效和动态资料。缺原件先用项目已有资源索引、拉包、恢复、解码工具核查。按原功能、布局、操作过程、提交时序及已批准差异还原，原实拍缺失时明确可验证范围。

开工先查当前离线产品对战役多人协作是否已有决定。原版包含队伍、邀请、协助、挑战确认、超时和多队战果。核正常单人发起条件、缺员行为、队长与成员权限、助战奖励或限制、断线及日切。若原服务端规则或本地授权不足，集中一次说明原始依据、选项、建议及影响，优先评估按原许可单人出战的离线方案。不能把 BattlePlayerNum=3 直接解读为必须三人或自动补机器人。未经批准不接真人服务、不对外分享、不生成虚假队友或假同意、不把本地对手称为真人。等待产品决定时继续无争议的配置、资源、页面及接口开发。已批准规则不重复询问。

三、同步接通 62811

1. 核正式 propTask.xlsx 第 28 章现有 62801～62810，按原 tbchaptertask.TaskId 数组仅追加 62811，NextChapterID 仍为 0。保留 62812～62815 及后续原定义，不提前派发。同步正式 Excel、官方导出、现有章节校验器与运行时检查。若现场已有更新，复核后保护，不倒退。
2. 核 62810 已领旧档、待领、未完成以及全章原止点加载。检查 RestoreSnapshot、InstallTasks、AdvanceCompletedChapter 对同章扩展的处理，新增实例只创建一次，不重发旧奖励，不清累计和激活基线。保留采集队列、工人、祝福、秘境暂离进度、临时背包、历史收据及战报。
3. 62811 原文“挑战领地战役关卡1”，实际条件 CampaignCompleteStage、OneParamCondition.Param1=1、目标 1，引导 1060001，主线手领 70001×10。按 MW-049 定义以真实指定关卡胜利结果确认，核战前已通关、提前领奖、失败、取消、错关、重复、回放与重启。不能仅因点击挑战、收到请求成功、打开结果页或领了关卡奖就代替真实胜利。核任务达成、战役关卡领奖和主线手领各自的实际提交时点。
4. 逐节点核 1060001～1060006。ShowMain → Main/MainPage/WorldBtn → Wait(0.8) → Manor/ManorMainPage/warLevelBtn → ManorWarLevel/ManorWarLevelMainPage/list/0/challengeBtn → ManorWarLevel/ManorWarLevelPartyPage/challengeBtn。核世界入口、主城与自己领地切换、动态列表首项身份、滚动复用、真实射线、弱引导、手指、遮罩、取消、等待重试、迟到回调和输入恢复。若已提前通关，按实际任务状态选择领取或前往，不强制重复挑战。
5. 核 UIManorMainView.RefreshWarLevel、OnClickWarLevelBtn 的场景位置及本人与访问他人领地的区别。原作在他人领地提示返回本人领地。按实际开放规则接入，不凭 62811 派发状态自创功能开关，也不复用秘境 1074 门槛代替真实依据。

四、一次完成战役系统

1. 全表配置。重新核 tbmanorbattle 500 行，当前 Type=0 有 400 行、Type=1 有 100 行。逐类核 ID、ShortName、Name、RewardItem、Type、Pop、Attribute、CombatPower、RecommendPower、Kill、Map、MaxWarLevelID。查清地图、敌方属性、击杀要求、难度、队伍类型、开放和展示区间。核第 1 关及代表性后续关卡、分段切换与末关。LevelMain 的列表显示上限和服务端可挑战条件分别核对。全量静态检查、隔离验证及实际打通层数分列，不要求逐场实打 500 关。
2. 参数与状态。核 tbmanorglobal 当前 InitManorBattleID=1、BattlePlayerNum=3、BattleWaitTime=30000、BattleMaxRound=20、BattleHelpTimesLimit=3、BattleRecordLimit=30、BattleLevelRankMinReq=20，以及 BattleCardRate、BattleCardLimit、WarCard 和相关参数的真实用途、单位与消费者。按原证据确定适用模式、费用、次数、时间、排行榜或权益边界，不能仅靠名称推断。
3. 主页面与奖励。恢复关卡列表、当前关定位、关卡详情、已过/待领/已领/锁定、挑战、奖励预览、红点、战力提示和返回。区分 CurLevelID、VisitManorLevelID、StagesState。核 GetLevelAwardRequest、ManorBattleRewardRequest、REWARDED 和原奖励弹窗。第 1 关 RewardItem 当前为 70062×5、70064×1、70008×4，与主线 70001×10、采集和秘境临时库存独立分账，实际数量以原表及正式业务结果核对。不能重复发奖或误将临时背包余额纳入战役到账。
4. 队伍与阵容。核 CreateOrRequestTeamInfo、ChallengeLevelTeamInfoRequest、ChallengeLevelCreateTeamRequest、ManorBattleHeroRequest、ManorBattleSetHeroRequest、TeamJoin/Quit/Kick/Swap、LeaderHasStartChallenge 和通知。按原调用及已批准本地边界实现可用队伍、战前调整、英雄选择、真实保存、合法性校验、退出和重进。区分玩家队员与出战英雄。原 UIManorWarLevelPartyView 发起前检查 HeroProxy.DeployedHeroes，空阵容拒绝。核无英雄、重复英雄、已占用、阵亡、主城上阵变化、重复发起和过期队伍。不得默认改写玩家上阵或强制最强阵容。
5. 确认与战斗。核 ManorBattleChallengeRequest、ManorBattleChallengeConfirmRequest、OnManorBattleNotice、ChallengeConfirmNotice、FinishManorWarBattleTeam、FinishManorWarBattle、QuitManorWarBattle。按真实流程实现等待、同意、拒绝、取消、超时及会话清理。请求成功不等于战斗胜利。复用战斗底座，真实接入英雄、装备、圣印、祝福、技能、属性和敌方配置。核队伍索引、战前快照、战斗地图、移动、技能、伤害、血条、轮次、击杀、倍速、队伍结束和最终结果。按原始依据判定胜负与过关，禁止只比较战力、模拟成功或播放预录结果。
6. 结算与战报。核 ManorWarStageId、ManorWarIsWin、ManorWarResults、ManorWarBattleKillCount、ManorBattleMsgListRequest、ManorBattleChallengeVideoRequest。实现真实胜败、结算展示、进度推进、奖励状态、记录列表、详情、原版可达回放和返回。冻结战斗输入与结果，回放不得重新扣费、发奖、增加协助次数或重复触发主线。核记录上限、空记录、过期引用、失败退出和重启。若原版功能仅依赖未提供在线数据，明确记录，不伪造。
7. 事务和恢复。复用当前经济、背包、任务观察、保存与迁移机制。确保关卡、队伍、挑战唯一标识、确认及战斗状态、战报、胜负、已领取关卡、资源、任务观察和持久收据一致。覆盖重复点击、异步迟到、并发关闭、断线或异常中断、完整重启、战后未领奖、领奖后回读和旧档升级。旧档无战役字段时从批准的初始状态迁移，不补造胜利。离开战役后秘境与领地状态按各自规则恢复，不能借退出战役清掉秘境暂存或自动结算。
8. 正式数字 ID、Excel 源表与项目官方导表、生成、加载链。预制、资源、场景、动作及材质通过原生工具制作。禁止手写生成代码、bytes、Unity YAML 或按任务/关卡 ID 特判。只核本批实际使用的资源和 Shader。机制缺口归本基础系统，不推给 MW-056 配表。

五、检查点与快测

MW-056 记录的可核历史辅助末点为产品下 client/Library/GameCLI/Continuous/Mystic-R3Entry/20261217-034552-cef66e36/checkpoints/00012.json，登记 SHA256 为 6bbb278ef8b36e821d902337d5be90402b985a413275e0440c533d563285a32e。开跑先核文件、父链、真实收据、在途状态与支持的加载方式。此档 62810 已手领，秘境难度 1 第 2 层暂离，70062×20 仍暂存。确认战役前后不串账。若证据变更或文件缺失，改用其他可核合法起点，不能手工拼接进度。只在受保护隔离副本接续，不能覆盖用户档。

按最新快测授权，开跑前核上次已扣未确认交易、招募、战斗及领地队列。仅向本机隔离副本补资源和已正式接入且资源就绪的缺少英雄，留输入输出哈希、增加项与逐字段差异。禁止改任务、激活基线、英雄上阵、穿戴、血量、战果、概率、时钟、队伍确认、战役进度、秘境状态或收据。通过真实界面复活、部署、挑战、领奖。辅助输入不能证明自然经济。历史辅助链、自然链、实跑专项、隔离逻辑分别报告。

六、独立整体验收

主 Agent 统一集成，安排与实施者分离的独立验收者分别核业务账本、原 UI 动态、架构规范和存档恢复，Unity 始终唯一操作者。先读 tools/continuous-01-14/INPUT.md，进入和重启后识别真实顶层弹窗。正式交接前集中验证合法起点、射线、页面就绪、DTO/Int64、两个页面的录制更新、磁盘、封片、异常清理、完整重启及用户档恢复。复用 start_capture/finish_capture MP4，核原片 PTS 与真实业务节点，慢取证移出短窗口。禁止另建通用工具或边正式验边修工具。

至少走通同一合法链，62810 已领旧档接续 → 62811 派发 → 任务前往 → 世界 → 自己领地 → 战役关卡 1 → 组队与编队 → 真实出战 → 胜利与解锁 → 分别核战役奖励、主线待领和手领奖励 → 战报及回放 → 完整重启 → 检查后续关卡、任务终点、秘境暂存及全部收据。具体领取和展示顺序按原调用。另验失败、取消、未达资格、重复点击、待领奖重启、下一关配置切换、战斗中断恢复和跨页面返回。无合法输入的分支记录缺少的前置和影响，继续所有可执行项。

跑正式代码、架构、Unity 编译、Console 检查和人工复核。历史基线与新增问题分列。1080×1920、1080×2400 和安全区代表实点，2160、2340 快核几何。重点核列表复用、确认弹窗、转场露底、立绘加载、战斗遮挡、奖励反馈、返回及输入恢复，不能仅凭账本签画面。

按系统独立交付边界先核战役是否已有正式轮次，沿用唯一台账，战役最多 3 轮含首轮。采集与秘境的既有记录保留，不重置、不借本次补跑旧范围。每个冻结候选仅一次整批交接，跑完全部可执行项；普通缺陷继续其他用例，已确认阻断不反复验证。分列产品失败、工具失败、业务未验和缺证。整批结束集中修复，仅复验失败、未验及受影响项，复用其余有效证据。通过即停，达到上限安全收尾，不换号追加。每次实跑前保护当时最新用户完整存档与原生命名空间双镜像。取消或异常也要封片、停用、逐值及哈希精确恢复。最终 Unity 停止未暂停，无活动备份或录制进程。

七、交付

交付到产品 tools/manor-campaign/，包括实际实现、原方法与配置字段映射、多人及本地规则依据、500 关覆盖、资源及正式导表、战斗和事务契约、62811 引导及奖励证据、存档迁移与隔离、每轮候选耗时和集中修复、独立结论、CLI/MP4/恢复索引、尚未覆盖的范围和后续接续条件。原片和敏感存档按规则留本机。

按证据更新并回读 MW-049，合并复核采集、秘境、战役三部分。只有原工单必要验收条款、真实消费者、独立签收及用户档恢复全部满足，才能签整单 done。未满足则按实保留状态和明确缺口。向 MW-056 留下第 28 章 62811 末点和可核的后续检查点。保护用户修改，不自动 Git 提交、推送或发布。完成战役后停止。
```
