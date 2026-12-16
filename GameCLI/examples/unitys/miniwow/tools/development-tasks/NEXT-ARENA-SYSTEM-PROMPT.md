# 第三批第一步 · MW-042 竞技场基础系统

复制下方完整代码块到新的 Miniwow 开发会话。

```text
继续 Miniwow 工程开发。本次只执行 MW-042 竞技场完整基础系统。直接完成可执行的开发、正式配表、原生资源制作、集成、独立整体验收、集中修复和工单回读。常规技术决策自主处理，不等计划审批。覆盖 MW-053 中的竞技场次数契约，其他末章功能不在本次范围。交付后停止，不推进圣印塔、圣印或第 15～26 章集中配表。

一、工程与基线

工程根目录 D:/sv_client/game-cli/GameCLI，产品 examples/unitys/miniwow，唯一 Unity 工程为产品下 client。使用最新 pwsh.exe。先读根与产品 AGENTS.md、产品 skills/miniwow-project/SKILL.md、根 skills/oathx/development-rules/SKILL.md、skills/oathx/references/development/README.md 和相关 CONFIGURATION、SYSTEMS、FRAMEWORK 章节、适用模块技能。Unity 实现前执行源码漂移检查，核实际参考方法、目标框架重载、调用方及失败取消和清理路径。先核变化再更新过期结论，不能直接刷新基线。

读产品 tools/development-tasks 内 DEVELOPMENT-WORKFLOW.md 全文、README.md、SYSTEM-DEVELOPMENT-ROADMAP.md、CHAPTER-CAPABILITY-PLAN.md、chapter-task-capabilities.csv。用 tasks-db.mjs --check、--ready、--get 核 MW-042、060、063、068、070、076、077、053、055、078 的实时定义、前置、进展与轮次。核 HEAD、工作区、当前工程、已有用户修改和 Unity 操作者。读 tools/task-dialogue-guide-foundation/ 下 DELIVERY、DEFERRED、GUIDE、SAVE 及 matrix 相关记录，核最新战斗、英雄、装备、经济、存档、上阵、引导、适配和性能交付。保护前 14 章及测试版已有功能。不挪用旧工单额度，不因章节尚未开放而只交研究报告。

二、原作证据和产品边界

开发者和独立验收者分别实际阅读 research/code-study/managed/decompiled/HotUpdate 下 Zombie/PvPArenaProxy.cs、ArenaBattleController.cs、UIPlayModeView.cs、UIPvPRankView.cs、UIPvPArena 系列 Challenge、Prepare、Adjust、PlayerBubble、BuyCount、Battle、Result、Statistic、Record、Reward、UpRank、Shop 视图。核 UIMainView、TaskProxy、GuideManager、PlayerProxy、BattleUtility、相关 zfoocs 请求响应、错误处理、通知、调用方及真正可达入口。核原版 FairyGUI 的 Main、PlayMode、PvPArena 组件、布局、素材、图集、角色资源和动态资料，缺原件优先用项目已有资源工具检索、拉取、解码和核版本。禁止以类名、静态组件、历史摘要代替实际调用证据。

复查 research/config-study/tables 下 tbrankpvprobot（当前 1053 行）、tbrankpvprobothero（1914 行）、tbrankpvpreward（500 行）、tbglobal、tbfeatureunlock、tbtask、tbchaptertask、tbguidetask、tbitem、tblanguage 和英雄、属性、技能、阵容、商店及资源引用。核 Scope、Heros、Lv、Star、Attribute、Power、HistoryRank、Reward 的实际消费。逐个核 PvpRankChallengeCount、PvpRankChallengeCost、PvpRankShopItem、PvpRankRefresCost、PvpRankCrushPct、PvpMatchConfig1～5、PVPVictoryRewards、PVPDefeatRewards、PvPInitialPoint、ActualPvPBattleCount、ActualPvPBattlePoints 的单位、适用玩法和真实用途，不因字段带 PVP 就混用不同玩法。

设计前明确对手及排名来源。优先核已有本地产品决定，建议离线版采用原表机器人阵容与本地排行。该建议尚不代表用户批准服务器缺失规则。不能自行接真人匹配、真实服务、付费或外部账号，不能伪装真人或编造在线排名。若已有依据仍无法确定离线方案、匹配区间、积分与名次、挑战消耗时机、碾压判定、每日重置、奖励发放等实质产品规则，将缺失依据、可选方案、建议与影响集中一次询问。在等待时继续不依赖该决定的配置、资源、页面与接口工作。已获批准的决定不重复询问。

三、一次交付完整机制

1. 入口及开放。核 tbfeatureunlock 1023 Pvp、ChapterTask 61501、Function_26、弹窗与主城试炼页签。61501“与兄弟对话”原奖励为 70041×1。核达成、领取、开放、次数到账的真实先后关系。确认 UIPlayModeView.OnClickArena 打开 PvPArena/PvPRankPage 及原页关闭、返回、锁定提示、排名和积分展示。按原入口和可见状态还原，禁止添加常驻测试入口。

2. 排名与对手。实现本人名次、积分、未上榜、历史最佳、排行列表、对手信息和防守阵容。核 RequestRankAndPoints、RequestRank、SetDefendTeam、ViewPlayer、OpenChallengeListView、RefreshChallengeList 的实际数据更新及页面顺序。处理合法机器人引用、列表不足、刷新代价、重复请求、过期目标、列表复用、长整型 UID，不能将展示索引作为持久身份。

3. 次数与经济。核 70041 和 70042 的原定义、合法来源、上限、消耗与消费者。区分 RequestBuyCount(Action<int>) 查询当日购买次数与 RequestBuyCount(Action) 真实购买。按原证据处理价格、日限、余量、资源不足、刷新、取消、防重、跨日、离线及重启，不能套用其他系统日切规则。核原竞技场商店、排名奖励、战斗奖励、兑换及提示的实际可达关系。真实启用且属于该系统的页面和消费者要完整接入，未启用分支留原始依据。

4. 编队和战斗。核 OpenChallengePrepareView、进攻与防守阵容、英雄可用性、顺序、重复选择、空位、替换、保存、对手查看及战前取消。复用现有战斗底座、英雄真实等级星级、装备、技能和属性。核玩家与机器人属性来源，防止重复叠加。不要直接套用副本特有的集结、体力、税金或掉落规则。按原调用实现真实对战、角色动作、伤害、技能、血条、倍速、退出、结算、统计和恢复。禁止随机指定胜负、播放预制结果或直接增加计数。

5. 结算与回放。原 StartBattle 成功响应有 battleMeta 时走 BattleMetaToData 和 ArenaBattleController，缺 battleMeta 时直接进入结果页。逐项查证分支条件，禁止把加载失败当合法快速结算。核结算与可见动画的先后、胜负、升降名次、历史排名奖、奖励入账、再次挑战、战报、RequestViewVideo、QuitBattle、Spine 加载和销毁。回放须复用原战报，不重复消耗、发奖、改排名或计数。验证取消、失败、迟到回调、重开、连续点击和完整进程重启。已有经济及存档机制统一处理挑战唯一标识、扣费、收据、奖励、积分、结果、任务观察与中断恢复。兼容旧档，不补造历史胜场或奖励。

6. 任务和引导。按原配置核以下四个位置，任务 ID 只用于定位，禁止专用业务分支。
- 第 15 章第 2 项 61502，CumulativePVPTimes 累计 1 次。
- 第 18 章 61801，同条件累计 4 次。
- 第 24 章 62401，同条件累计 7 次。
- 第 114 章 64226，PVPTimes 独立 3 次。单独核激活基线，禁止历史累计直接抵扣。
核真实挑战何时算参与，区分战败与发起失败、取消、无效请求、重复结算、回放、退出和恢复。复用 TaskSystem、VillageTaskObservations 和现有持久收据，对同一结果只计一次。只在 MW-053 留竞技场部分依据，不关闭整单。

核共享引导 1025003～1025012，按原条件及后继从 Main/MainPage/Tabs/2 到 PlayMode/PlayModePage/list/0/enterBtn、PvPArena/PvPRankPage/challengeBtn、PvPArena/PvPArenaPreparePage/playerList/4/challengeBtn、heroList/0～4 和最终 challengeBtn。按原实际调用核不同页面与目标，验证真实按钮、动态索引、等待、取消替换、遮罩、滚动、输入恢复与对象销毁，不能只发无人接收的事件。

四、正式配置与资源

用数字 ID、Excel 正式源表、项目官方导表和加载链。原生资源与预制走正式工具，不手写生成代码、bytes 或 Unity YAML。全量核机器人、英雄及历史排名奖励引用，运行用例按真实类型和边界取代表，区分表行数与实跑数量。核实际需要的模型、动作、图标、特效、Shader 和原版 UI，复用最新英雄资源，不扩大为无关全项目铺量。原作布局、交互、节奏、时序、反馈和清理按实际依据复原，批准的本地差异逐条留证。原始画面缺证处如实记录。

五、合法验证与独立整体验收

当前竞技场原开放条件位于第 15 章。开工先查是否已有自然可达前置。本次不修改第 14 章止点，不提前派发 61501 或 61502，不改档、调时、伪造资格或通过 GM 注入冒充自然验收。若当前只能到第 14 章，完成所有可执行的正式实现与配置，验证锁定、共用入口、实际可达链、原生装配、原表引用、编译及隔离规则和事务检查。把自然开放、真实对战、领奖和任务实点待验项明确挂回 MW-042，MW-055 提供后续自然入口。禁止为已知阻断反复空跑，不能把未完成代码留待配表。需要用户决定的合法验收路径与前述产品规则一起询问。

如合法可达，至少走通真实存档→试炼→竞技场→查看或调整阵容→选择真实对手→挑战→战斗及结果→核次数、排名、奖励和任务观察→战报回看→完整重启恢复。覆盖两组以上合法参数、胜负、挑战次数不足、购买与刷新、取消、防重、过期结果、排名奖励、重启中断和跨日。自然运行、隔离检查及尚未可达的章节联验分别记录。

主 Agent 统一集成，安排与实施者分离的独立验收者，Unity 仅一个操作者。正式验收前集中验证现有工具链、真实射线、页面就绪、DTO/Int64、存档双镜像、重启、录制和异常收尾。复用 start_capture/finish_capture MP4，原片 PTS 对照真实业务节点，慢取证移出短窗口。不得扩展无关通用工具或边验边改工具。执行正式代码、架构、Unity 编译、Console 与人工复核。1080×1920、1080×2400 和安全区代表实点，2160、2340 快核几何，范围限实际使用的资源和 Shader。

独立核功能与业务账本、原界面及动态、规范架构、存档与恢复。MW-042 使用自己的唯一台账，先核已用轮次，最多 3 轮含首轮。每个冻结候选只整批交接一次，跑完所有可执行项，普通缺陷不暂停无关用例。产品失败、工具失败、业务未验和缺证分开。集中修复，仅复验失败、未验及受影响项，复用其余有效证据。通过立即结束，达到上限安全收尾，不换编号追加。每次实跑保护当时最新用户全档和完整原生命名空间双镜像。取消、异常均须封片、停用、逐值及哈希精确恢复。最终 Unity 停止未暂停，无活动测试备份和录制进程。

六、交付

统一交付到产品 tools/arena-system/。包含实际实现、原方法及字段映射、服务端缺口与本地批准规则、配置与资源覆盖、对手和战斗结算契约、胜负奖励及存档迁移、四项任务与十个引导节点矩阵、独立验收结论、候选版本、每轮耗时和集中修复、CLI/MP4/存档恢复证据索引、缺陷和后续自然联验清单。敏感存档与大体积原片按现有忽略规则留本机。

按实际证据更新 MW-042，必要时在 MW-053、MW-055 记录接口及待联验条件，回读数据库。必要真实消费者、独立验收或全档恢复未通过时不签整单 done。保护已有成果，不自动 Git 提交、推送或发布。本次只做竞技场，完成后停止。
```
