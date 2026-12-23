# 第四批第四步 · MW-050 领地抢夺和 MW-053 助威部分

复制下方完整代码块到新的 Miniwow 开发会话。

```text
继续 Miniwow 工程开发，执行第四批第四步，完整交付 MW-050 领地抢夺、祝福联验和 MW-053 的领地助威部分。复用现有领地资源、工人、采集队列、祝福、经济、存档和任务系统，补齐真实交互与结算。按最新同步开放规则，从 62811 接到第 33 章第 5 项 62908。直接完成开发、正式配表、原生资源制作、集成、独立整体验收、集中修复和工单回读。常规技术决策自主处理，不等计划审批。本次不执行 MW-056 第 27～40 章整批配表，不开放第 114 章，不开发无关社交或在线服务，交付后停止。

一、工程与前置

工程根目录 D:/sv_client/game-cli/GameCLI，产品 examples/unitys/miniwow，唯一 Unity 工程为产品下 client。使用最新 pwsh.exe。先读根和产品 AGENTS.md、产品 skills/miniwow-project/SKILL.md、根 skills/oathx/development-rules/SKILL.md、skills/oathx/references/development/README.md、相关 CONFIGURATION、SYSTEMS、FRAMEWORK 章节和适用模块开发与验收技能。Unity 实现前执行源码漂移检查，实际阅读参考方法、调用方、框架重载、失败取消和清理路径，过期结论先核实，不能直接刷新基线。

实读产品 tools/development-tasks/ 下 DEVELOPMENT-WORKFLOW.md 全文，尤其 2026-12-16 章节快测和基础玩法与章节同步交付规则，以及 README.md、SYSTEM-DEVELOPMENT-ROADMAP.md、CHAPTER-CAPABILITY-PLAN.md 和 chapter-task-capabilities.csv。用 tasks-db.mjs --check、--ready、--get 核 MW-048、049、050、053、056、060、076 及关联工单的定义、状态、最新授权和已用轮次。核 HEAD、工作区修改、Unity 操作者，保护用户已有成果。

规划时 HEAD c92cb75a。MW-048、049 已 done，MW-050 已 ready，Aura 祝福机制已有通过证据。MW-053 只做助威的通用业务和任务观察，保留招募、竞技场与末章联验边界。实读 tools/manor-resource-system/ 下 DELIVERY、CONTRACT、TABLES、CHAPTER、VISUAL、ROUNDS，tools/manor-mystic-realm/ 下交付与恢复记录，tools/manor-campaign/ 下 DELIVERY、CONTRACT、BATTLE、ROUNDS，tools/continuous-01-14/INPUT.md，tools/task-dialogue-guide-foundation/ 下 DEFERRED、GUIDE、SAVE 及 matrix。核现有塔、装备、英雄、区域、建筑、战斗、经济及存档契约，复用已验成果。

二、先核原始机制和本地交互边界

开发者和独立验收者分别实读 research/code-study/managed/decompiled/HotUpdate/Zombie/ 下 ManorProxy.cs、ManorGameMode.cs、ManorResourceEntity.cs、ManorCollectHelpData.cs、UIManorMainView.cs、UIManorLootView.cs、UIManorResourceCom.cs、UIManorResDetailView.cs、UIManorResWorkerView.cs、UIManorCollectHelpView.cs、UIManorCollectHelpBubble.cs 及队列、召回、日志、工人、资源通知和实际道具页面。核 LaunchQuery、分享解析、场景返回、TaskProxy、GuideManager、AuraProxy、UIAuraCom 及实际 zfoocs 请求响应、通知、失败和清理路径。查明采集、抢夺、助威、领地战役协助的区别。禁止将战役组队、普通采集、点击分享或打开页面计作助威获胜。

实读 research/config-study/tables 下 tbmanorglobal、tbmanorlv、tbmanorfunction、tbmanorresource、tbmanorworkers、tbmanorworkerquality、tbmanorworkerfetter、tbaura、tbfeatureunlock、tbchaptertask、tbtask、tbtaskunlock、tbguidetask、tbconversation、tbguidetrigger、tbitem、tblanguage 和真实引用表。核原 FairyGUI 的 Main、Manor、Lord、分享提示、场景、按钮、动态列表、图集、工人模型、转场和特效。缺原件优先走项目已有资源库和拉包、恢复、解码工具，按可证原始资料与已批准差异实现，禁止凭名称或静态图补造规则。

设计前核已有离线产品授权。原版有其他领主、陌生人、对手列表、资源争夺，以及其他玩家分享链接进入助威的语义。若尚无授权，集中提出产品决定，建议采用明确标识的本地对手和可持久化的独立领地状态，通过本地邀请入口复用原助威解析和完整结果判定。此为建议，不能当作已批准。说明对手生成、资源归属、参与方、争夺胜负、收益分配、助威邀请和有效期、失败与日切等规则的原始证据及缺失项。没有明确授权不接真人服务、不发送外部消息或分享、不访问其他玩家账户，不伪造真人、虚假胜利或已同意的邀请。不得照搬竞技场机器人或领地战役单人规则。等待必要产品决定期间继续有依据的配表、资源、入口和既有接口检查。

三、入口和完整玩法

1. 核 UIManorMainView.lootBtn、ManorProxy.GlobalCfg.LootOpenLevelLimit，原表当前为领地 2 级。核未解锁提示、达到条件后真实入口和返回。按真实资格开放，不能等主线 62908 才创建入口。核 RequestLootList(refresh)、RequestStarEnemy、目标预览、刷新、列表排序、访问对方领地、返回本人领地、已过期和已失效目标。按实际消费查 StrangerFirst/Second/Third、StrangerRange、SearchTimes、TopEnemyQuantitativeLimitation、EnemyExpired 的单位和限制。区分玩家 UID、资源实例与列表位置，不能用索引代替所有权。
2. 复用已有真实采集状态机。核 RequestSetWorkersTest 预估与 RequestCarryResource 的提交区别。isDefend 为真走 ManorCollectRequest，为假走 ManorLootRequest，核 uid、resourceId、workerIds、cardNum。按实际原作还原派工、选择与一键、确认、移动、到达、进度、攻击及防守、召回、胜败、结算、日志、提示和反馈。核同一工人并发占用、过期点位、资源已空、目标变更、刷新、保护期、体力、人数和道具限制。不能把预估或派工成功直接当抢夺到账。
3. 核 ResProtect、RobLowDecay、RobHighBonus、HelpLimitTime、ResHelpMax、HelperLimit、KickCardProtect、InsertCardProtect、InsertNoProtectTime 及实际使用的卡片、挑战或协助条件。按实际启用范围实现保护、反制、限制和费用。原版采用何种结算按实际协议与批准规则处理，不能擅自套用普通战斗。分别记录资源点初始、已分配、实际转移、剩余、损失和各方实得，验证守恒、防重及到期处理。
4. 助威追踪 CreateCollectHelpShare、ParseCollectShareData、LaunchQuery、RequestHelpInfo、OpenCollectHelpPage、RequestHelpDetailData、RequestHelpResource、ManorCollectHelpData 与实际返回通知。核领主、资源、被助威方、助威者和工人的独立身份，邀请有效期、已结束、重复进入、自助、名额上限、错误目标、取消和重启。按已批准交互渠道验证帮助他人后其真实胜利、失败和未决过程，只有符合条件的实际胜利结果才计数，不能以助威请求成功代替。原协议无权威判定依据的部分列明本地差异。
5. 延续现有真实时钟、离线队列及存档版本，使用长整型 ID、持久事务、唯一结算标识和状态版本。覆盖在线到期、跨会话、关页、前后台、离线重进、回拨和迟到请求。争夺结束、召回、刷新、资源失效同刻发生时按查证的处理顺序保证一次结算。资源归属、工人释放、疲劳、费用、奖励、助威结果与主线观察保持一致。旧档迁移不补造对手关系、历史胜利或任务进度。已有采集、祝福、秘境暂存与战役账本不能串账。
6. 对照原页面重建交互、排序、列表复用、实际射线、遮罩、输入恢复、关闭返回、会话清理及动态反馈。核访问他人领地时本人专属操作的限制。不得用空页面、虚假按钮或补一句提示代替可交付业务。

四、主线接续和真实观察

按原 tbchaptertask.TaskId 顺序，从第 28 章原已派 62801～62811 接续下列 59 项，逐位对照原表、CSV、Excel、运行数据和真实消费者。不得按 ID 排序。

第28章（4项） 62812 → 62813 → 62814 → 62815
第29章（10项） 62901 → 62902 → 62903 → 62904 → 62905 → 62906 → 62909 → 62910 → 62911 → 62912
第30章（14项） 63001 → 63002 → 63003 → 63004 → 63005 → 63006 → 63007 → 63008 → 63009 → 63010 → 63014 → 63015 → 63016 → 63017
第31章（11项） 63101 → 63102 → 63103 → 63104 → 63105 → 63106 → 63107 → 63108 → 63109 → 63110 → 63111
第32章（15项） 63201 → 63202 → 63203 → 63204 → 63205 → 63206 → 63207 → 63208 → 63209 → 63210 → 63211 → 63212 → 63213 → 63214 → 63215
第33章（5项） 63301 → 63302 → 63011 → 63012 → 62908

接通第 28→29→30→31→32→33 章，第 33 章本次只派发前五项，NextChapterID=0。保留 63303 起后续任务定义及原序。同步正式 Excel 和原有章节校验器，覆盖 62811 原全领、待领、进行中档及同章延长。若现场已有合法进展，先核实并保护。核 RestoreSnapshot、InstallTasks、AdvanceCompletedChapter，不漏派、不重发、不覆盖旧激活基线。

第 28～32 章只补必要接续内容。核 30 级三槽装备人数、三店 8～9 级、幽暗沼泽探索、村庄与 14/15 人入驻、月影湖第 7～30 关的必要前置及真实胜利。重点核 63002 指定地区 3 品质 4 的 30 级橙色副本与 63003 装备条件，不能用普通副本替代。63212 通关 103030，63213 切换到地区 4 环形山脉，63214、63215 旅店和医院升至 31 级。核当期经济来源、关卡与英雄资源、掉落及真实业务观察。仅补当前必需的同类型资源，缺机制归所属基础系统，不加任务 ID 特判。

第 33 章按原序逐项接通：
- 63301 与兄弟雷恩对话，核 1000040、原组 3051、节点 3051001 及场景交互，避免复播旧章节对话。
- 63302 UpBlessTotalTimes 累计升级 30 次领地 Aura。复用 1022 及 1061001 链，核真实材料消费、历史累计、重复请求与属性效果，不能混入另一 Bless 系统。
- 63011 ManorGatherResourceTimes(-1,0) 要求实际采集 1 次，沿用任务激活后统计，不得把抢夺或助威混入。
- 63012 核圣印塔第 70 层、参数 10070 与真实通关收据。便捷测试允许正常已有加速及跳过，不能改层数、写战果或直接补胜利。先估算必要层次、可用资源与录制空间，连续操作按节点分段。
- 62908 ManorPlunderResourceTimes 目标 1，实查统计起点、归属和成功条件，真实抢夺成功后手领 70001×10，完整重启不重发。核已有抢夺记录、任务激活后的新结果、失败和重复收据。此项为第 33 章第 5 项。

逐节点核 9014001～9014006，ShowMain → Main/MainPage/WorldBtn → Wait(1.2) → Manor/ManorMainPage/lootBtn → Manor/ManorLootPage/scrollCom/neighborCom/playerList/0/goBtn → Manor/ManorMainPage/sceneCom/res_3。按真实首项和访问中的资源点定位，核页面就绪、弱引导、手指、等待、取消替换、列表滚动、遮罩和清理。不能强造首行或资源点。

MW-053 仅接助威机制。核第 114 章 64224 的 ManorCheerOthersWinTimes 目标 3，按激活后的实际助威胜利观察和持久防重。1073001～1073004 为 ShowMain → WorldBtn → Wait(0.8) → Tips(20001)，原提示指向其他玩家分享链接。提示结束不能完成任务。实际助威业务与隔离条件检查分别留证，不提前派发末章或宣称已自然完成 64224。

五、配置与合法快测

正式使用数字 ID、Excel 源表和官方导表、生成、加载链。通过原生工具制作预制、场景、动画、材质和资源，不手写生成代码、bytes 或 Unity YAML。只核本批实际使用的资源和 Shader。

MW-056 登记的历史辅助接续点为产品下 client/Library/GameCLI/Continuous/Campaign-R2Main/20261217-044451-75994808/checkpoints/00020.json，登记 SHA256 为 8bcc5da17a88672db13610b37537150711de4228d57423dc4db972e2e9bf45eb。先核最新文件、父链、真实收据、支持的加载方式和在途事务。原记录为 62811 已领、战役 1 已领、2 未出战，秘境 1-2 暂离、70062×20 暂存。不要错用 00021 第二关另测分支。不可用时找其他可核合法起点，不拼接进度。

仅在受保护本机隔离副本上按最新快测授权补资源和已正式接入且资源就绪的缺少英雄，记录输入输出哈希、增加项与逐字段差异。确认已扣未结的交易、招募、战斗和队列。禁止改任务、激活基线、英雄上阵、穿戴、血量、工人状态、资源所有权、对手结算、塔层、概率、时钟、战果或收据。真实点击完成必要业务。自然链、历史辅助链、隔离验证分列，辅助资源不能证明自然经济。

六、独立整体验收与交付

主 Agent 统一集成，安排与实施者分离的独立验收者核业务数据、原 UI 动态、规范架构、存档与恢复。Unity 始终唯一操作者。先读 tools/continuous-01-14/INPUT.md 处理顶层弹窗。正式交接前集中验证合法起点、射线、页面就绪、DTO/Int64、两个不同页面的录制更新、封片、磁盘、异常收尾和完整重启。复用 start_capture/finish_capture MP4，按业务节点和原片 PTS 核时序，慢取证移出短窗口。不另建通用框架或边正式验边改工具。

先尽早跑通一个合法可达的抢夺代表链。正式目标从同一合法 62811 末点接续 59 项，实测祝福、采集、塔层、62908 前往、目标选择、访问、实际派工、争夺结算、收益、主线手领和重启。另验助威真实胜败、无效邀请、重复、取消、目标失效、在途退出、离线恢复、回本人领地及旧系统数据隔离。阻断时保存实际止点，继续其余合法可执行用例。屏幕和账本互证，不拼接不同分支冒充连续通关。

跑正式代码检查、架构检查、Unity 编译、Console 与人工复核，历史问题与新增问题分列。1080×1920、1080×2400 及安全区代表实点，2160、2340 快核几何，查动态列表、资源点、输入、奖励反馈和页面清理。

抢夺与助威本次共享唯一台账，先核本范围历史，最多 3 轮含首轮。复用祝福等已有证据，旧轮次不重置、不擅自追加。每个冻结候选仅一次整批交接，跑完全部可执行项。普通缺陷不暂停无关用例，已确认阻断不反复验证。产品失败、工具失败、业务未验及缺证分别记录。整批后集中修复，只复验失败、未验和受影响项。通过即停，达上限安全收尾。每次实跑保护当时最新用户全档和完整原生命名空间双镜像。异常或取消也必须封片、停用、逐值及哈希精确恢复。最终 Unity 停止未暂停，无活动备份及录制进程。

统一交付至产品 tools/manor-plunder-cheer/，包含正式实现、原方法字段与批准差异、交互和结算规则、资源归属账本、59 项逐位矩阵、存档兼容、引导对照、每轮候选耗时缺陷与集中修复、独立结论、CLI/MP4/恢复索引及待验清单。敏感存档和大体积原片留本机忽略目录。

按实际证据更新并回读 MW-050，祝福与抢夺均满足原定义才可结案。MW-053 只追加助威部分证据，保持末章待联验。给 MW-056 留下当前止点、可复现检查点和后续章节衔接条件，不签整个内容批。保护用户已有修改，不自动 Git 提交、推送或发布。完成本系统后停止。
```
