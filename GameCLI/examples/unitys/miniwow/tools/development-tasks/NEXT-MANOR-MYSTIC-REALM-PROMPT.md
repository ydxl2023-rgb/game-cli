# 第四批第二步 · MW-049 领地秘境

复制下方完整代码块到新的 Miniwow 开发会话。

```text
继续 Miniwow 工程开发，执行第四批第二步，只做 MW-049 的领地秘境部分及其必要主线接续。直接完成开发、正式配置、原生资源制作、集成、独立整体验收、集中修复和数据库回读。主线从已接通的 62702 延长到第 28 章第 10 项 62810。常规技术决策自主处理，不等计划审批。完成后停止，不接 62811 领地战役，不开发抢夺、助威，不执行 MW-056 整批配表。

一、工程和前置

工程根目录 D:/sv_client/game-cli/GameCLI，产品 examples/unitys/miniwow，唯一 Unity 工程为产品下 client。使用最新 pwsh.exe。先读根与产品 AGENTS.md、产品 skills/miniwow-project/SKILL.md、根 skills/oathx/development-rules/SKILL.md、skills/oathx/references/development/README.md 及相关 CONFIGURATION、SYSTEMS、FRAMEWORK 章节和适用模块技能。Unity 实现前执行源码漂移检查，实际阅读参考方法、目标框架重载、调用关系、失败和清理路径。结论过期先核变化，不直接刷新基线。

实读产品 tools/development-tasks/ 下 DEVELOPMENT-WORKFLOW.md 全文，特别是 2026-12-16 章节快测、基础玩法与章节同步交付规则，以及 README.md、SYSTEM-DEVELOPMENT-ROADMAP.md、CHAPTER-CAPABILITY-PLAN.md、chapter-task-capabilities.csv。用 tasks-db.mjs --check、--ready 和 --get 核 MW-048、049、050、055、056、060、068、076 的完整定义、前置、状态和历史轮次。核 HEAD、用户修改、Unity 操作者和已有产品决定。

规划时 HEAD 4af4663d，MW-048 已签收，MW-049 已 ready。049 的采集、秘境、战役分别留证，复用既有采集成果。本次只签秘境实际通过范围，战役另行开发。读 tools/manor-resource-system/ 下 DELIVERY、ROUNDS、CHAPTER、CONTRACT、TABLES、VISUAL、EFFECTS 和独立结论，tools/continuous-01-14/INPUT.md、tools/mainline-chapters-15-26/ 交付与账本、tools/task-dialogue-guide-foundation/ 的存档、引导与矩阵。核领地、战斗、英雄、装备、圣印、祝福、经济、计时和存档的实际实现。

二、原始依据

开发者及独立验收者分别实读 research/code-study/managed/decompiled/HotUpdate/Zombie/ 下 ManorProxy、ManorGameMode、UIManorMainView、ManorDungeonBattleController、ManorDungeonBattleGameMode，以及 UIManorDungeon 系列 Start、SelectMode、SelectStage、Main、Overview、MapGrid、GameplayTips、NextLevel、Backpack、WorkerEvent、WorkerPreview、Deploy、Battle、BattleEnd、Sweep、SweepOverview、SweepEmptyRecord、SweepRecord、SweepWorker 页面。核真实调用、zfoocs 协议与响应、通知、错误、返回、异步和销毁路径，连同 TaskProxy、GuideManager、功能开放、道具、工人及属性消费者一起查明。区分 ManorDungeon/MysticRealm、ManorWar/Campaign、圣印塔和普通副本。

核 research/config-study/tables 下 tbmysticrealmmain、tbmysticrealmscene、tbmysticrealmfixlayout、tbmysticrealmrandomlayout、tbmysticrealmresource、tbmysticrealmchoice、tbmysticrealmworker、tbmysticrealmworkerprobabilitypreview，以及 tbglobal、tbmanorglobal、tbmanorfunction、tbmanorworkers、tbmanorlv、tbfeatureunlock、tbchaptertask、tbtask、tbtaskunlock、tbguidetask、tbitem、tbbattle、tblanguage 及实际引用表。

重新核原表 100 个难度定义、1000 行场景，其中 700 行 Template、300 行 Fix。固定布局表 1129 行、随机布局表 143 行、资源表 1000 行、选择表 300 行、工人表 21 行、概率预览表 10 行。按 MainId、Level、Type、LayoutEffect、ResourceId、BattleId、BattleNeedPower 核真实引用，区分布局条目数和关卡数。全量核引用及机制类型，实际运行按类型和风险选取代表，分别留证。

核原 FairyGUI Main、Manor、ManorDungeon 组件、布局、图集、素材、地图、动作、特效、转场与动态资料。缺原件先走项目已有资源工具检索、拉取、解码并核版本。按原功能、操作过程、时序及批准差异实现，不能自创布局、流程或以替代图代签。原实拍缺失时标明可验证范围。

三、同步接通主线

1. 原功能 1074 ManorSecretRealm 以 62701 为开放前置。核真实触发时点、解锁提示、世界入口及领地右侧功能列表。达到条件的玩家应能正常进入，不等 62810 派发才显示。保留 62701、62702、采集队列、祝福、历史余额及收据。
2. 按 tbchaptertask.TaskId 原序新增 16 项。第 27 章保留前两项，接 62703、62704、62705、62706、62707、62708，然后连接第 28 章。第 28 章只派发 62801、62802、62803、62804、62805、62806、62807、62808、62809、62810，NextChapterID 保持 0。保留 62811～62815 原定义和顺序。同步 Excel、导出、加载和现有校验器，核 tools/manor-resource-system/chapter.py 及原 62702 止点检查，不能删掉原序断言或按任务 ID 特判。
3. 第 27 章核累计招募 27 次、通关月影湖 1 和 4、三店升到 7 级。第 28 章核幽暗沼泽探索等级 2、真实副本、村庄 8 级、13 人入驻、至少 30 级的武器/防具/饰品分别 2 人及通关月影湖 6。按原表核 103001～103006 及前置区域、敌人、技能、等级、配方与经济来源。补齐本批必需的同类型资源与既有玩法接入，已满足的累计项按真实状态领取。
4. 62809 核 ManorGatherResourceTimes(-1,0)、目标 1 和 1071001，验证激活后真实采集、参数匹配、在途、到账、重启及防重。62702 的首次采集标志不能代替本次进度。给 049 的采集部分追加证据。
5. 62810 核 MysticRealmCompleteStage、OneParamCondition.Param1=1、目标 1，原任务为探索领地秘境难度 1 第 1 层，手领 70001×10。沿协议确认难度、场景、层号及正式完成节点。原首层 BattleId=0，难度 1 第 10 层配置 BattleId=2000004。分别验证首层真实达成和实际战斗，不给首层凭空增加战斗条件，不将打开、移动或任意战斗胜利直接算过层。核提前探索、任务激活、失败、中断、重复和恢复。
6. 逐节点核 1059001～1059006。ShowMain → Main/MainPage/WorldBtn → Wait(0.8) → Manor/ManorMainPage/rightFuncList/0 → ManorDungeon/ManorDungeonStartPage/enterBtn → ManorDungeon/ManorDungeonSelectStagePage/enterBtn。验证动态列表、页面就绪、真实射线、弱引导、手指、遮罩、等待、取消、替换、输入恢复与迟到回调。已有未完秘境按真实继续入口处理。
7. 验证 27 章原两项全领、待领、进行中旧档，核 26→27 和 27→28 的受影响路径。检查 RestoreSnapshot、InstallTasks、AdvanceCompletedChapter 对同章延长和后继的处理。保留历史进度、激活基线、经济及收据。62810 领取后完整重启不重复派发或发奖，不派发 62811。

四、完整可玩机制

1. 核 RequestMysticRealmInfo、RequestMysticRealmStart，恢复模式、难度选择、开放、继续探索、次数、票券、说明和预览。核 tbglobal 的 MysticRealmInitAp、MysticRealmCostAp、MysticRealmDailyExploreLimit、MysticRealmTicketId、MysticRealmSweepRecordValidTime 单位、扣除时点、刷新及 useItem 在不同请求的含义。覆盖不足、取消、重入、跨日及重启。
2. 实现固定布局和模板加权布局，按原方法处理地图生成、坐标、节点可达、迷雾或显示状态、移动、行动力、事件、资源、选择、出口和过层。核 RequestMysticRealmMove、RequestMysticRealmChoice、RequestMysticRealmNextLevel 的提交、失败、动画、清理和越界。完整保存本局生成结果和已消费节点，重进不能重抽获利。
3. 核工人事件、招募、概率展示、tbmysticrealmworker.Ap、资源消耗与归属。分清秘境和现有领地工人的关系，不能非法占用采集中工人或重复结算。预览权重需查真实用途。
4. 核 RequestMysticRealmInitDeploy、RequestMysticRealmOneKeyDeploy、RequestStartMysticRealmBattle、MysticRealmBattleTeamFinish、QuitMysticRealmBattle。按原启用路径实现手选、快捷编队、队伍与位置校验、战力提示、实际出战、胜负、倍速、退出和恢复。复用现有战斗底座，核英雄真实等级、装备、圣印、祝福、队伍与战报索引。冻结输入，禁止静态结果、指定胜负或用播放代替结算。
5. 核 RequestMysticRealmTempBackpack、RequestMysticRealmSettle、RequestMysticRealmNextLevel、RequestMysticRealmEnd、RequestMysticRealmSaveRecord。区分临时持有、正式入账、过层、提前结束、失败、放弃及通关。查清无应答请求的实际持久化和后续通知。复用现有经济与存档事务，保证进度、次数、票券、行动力、工人、地图、奖励、记录和任务观察一致。重复、迟到、重入、中断重启均不能丢失或重复到账。
6. 核 RequestMysticRealmSweepStart、记录生成、保存和有效期、无记录状态、工人选择、预览、费用、结果与恢复。按原版实际启用关系完整接入。核记录重复使用资格、到期、取消、资源不足、领取防重及是否计主线。不能照搬圣印塔扫荡。仅有类定义而无实际调用的分支保留依据，不造入口。
7. 按原版完成全部实际可达页面、反馈、转场、列表复用、弹窗、遮罩、地图交互、资源释放和返回主城，检查重复开启及会话切换。一次盘点服务端独有的地图生成、事件概率、行动力、日切、战斗、临时背包、工人、层完成和扫荡规则。原资料及既有批准无法决定且影响产品结果的问题集中提出，提供证据、备选方案与建议，同时继续无争议部分。

五、正式配置及快测

正式使用数字 ID、Excel 源表与官方生成加载流程，资源预制、场景、动画、特效、材质走原生工具。禁止手写生成代码、bytes 和 Unity YAML。仅核实本批实际使用的资源及 Shader。机制缺口在基础工单完成，不移交后续配表。

MW-056 记录的历史辅助末点为 client/Library/GameCLI/Manor-R3/20261216-150528-23ec8929/checkpoints/00025.json。先核最新 R4 与其他合法检查点的文件、哈希、父链、原始进度和未完成事务，再选择可复现的起点。仅限受保护隔离副本接续。开跑前核已扣未确认的交易、招募、战斗、采集、阵亡、复活建筑和实际库存。
按最新快测授权仅向本机隔离副本补资源和已正式接入且资源就绪的缺少英雄，记录输入输出哈希、增加项和逐字段差异。不得改任务、激活基线、上阵、穿戴、血量、战果、概率、时钟、工人、地图、秘境进度或收据。招募、采集、掉落及自然经济结论须有真实业务事件。自然链、辅助链、历史档、隔离验证分别报告。

六、独立整体验收

主 Agent 统一集成，安排与实施者分离的独立验收者，分别核业务账本、原 UI 动态、规范架构和存档恢复。Unity 始终唯一操作者。按 tools/continuous-01-14/INPUT.md 处理顶层自动弹窗。正式交接前集中验证合法入口、射线、页面就绪、DTO/Int64、两个页面录制更新、磁盘、封片、完整重启和异常恢复。复用 start_capture/finish_capture MP4，按原片 PTS 与业务节点核时序，慢取证移出短窗口。禁止边验边改工具或扩展无关通用框架。

至少跑通同一合法测试链，从已领 62702 接续第 27 章后六项及第 28 章前十项，核 62809 真实采集 → 62810 前往 → 世界与领地 → 秘境入口 → 难度选择 → 真实探索 → 难度 1 第 1 层实际达成 → 待领及手领 → 完整重启。另核真实战斗层、胜败、固定和模板布局、中途退出重进、事件、背包、奖励及扫荡记录。没有合法输入的用例列明前置，继续其他可执行项。

执行正式代码检查、架构检查、Unity 编译、Console 和人工审查，历史问题与新增问题分列。1080×1920、1080×2400 和安全区代表实点，2160、2340 快核几何，核地图遮挡、输入、战斗、弹窗和返回。业务数据与原片互证。
本范围先核已用轮次并沿用唯一台账，默认最多 3 轮含首轮。MW-048 旧 4 轮仅复用有效证据，不追加旧单验收。每个冻结候选一次整批交接，跑完所有可执行项，普通缺陷不暂停无关用例。分开产品失败、工具失败、业务未验和缺证，不重复验证已确认阻断。集中修复后只复验失败、未验及受影响项，通过即停，不换号追加。
每次实跑保护当时最新用户全档和完整原生命名空间双镜像。异常或取消也要封片、停用、逐值及哈希精确恢复。最终 Unity 停止且未暂停，无活动备份和录制进程。

七、交付

统一交付至产品 tools/manor-mystic-realm/，含实际实现、原方法与字段矩阵、批准差异、源表及资源覆盖、地图与结算规则、16 项任务逐位证据、存档兼容、轮次耗时及集中修复、独立结论、CLI/MP4/恢复索引、未验项和后续条件。敏感存档和大体积原片保留本机忽略目录。

按证据更新并回读 MW-049 的秘境和采集部分，向 MW-056 留下正式止点、可复现检查点及接续说明。62811 领地战役另行开发，不能提前将整个 MW-049 标为 done。保护用户已有修改，不自动 Git 提交、推送或发布。完成本系统后停止。
```
