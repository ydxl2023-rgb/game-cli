# 第四批第一步 · MW-048 领地资源、采集与祝福

复制以下完整代码块到新的 Miniwow 开发会话。

```text
继续 Miniwow 工程开发，执行第四批第一步。以 MW-048 为主，合并 MW-049 的领地采集统计部分、MW-050 的领地祝福部分，作为一个完整基础系统交付。同步接通第 27 章 62701 与 62702，确保玩家能从第 26 章末正常进入领地、派工、采集、到账、升级祝福和恢复。直接完成开发、正式配表、原生资源制作、集成、独立整体验收、集中修复及工单回读。常规技术决策自主处理，不等计划审批。

本次不开发领地秘境、战役、抢夺、助威和其他独立系统，不执行 MW-056 第 27～40 章集中配表。只给 049、050 的对应部分留证，不关闭两张整单。旧 046、055 及其他系统的历史额度、缺陷和验收结论全部保留。

一、最新基线与规范

根目录 D:/sv_client/game-cli/GameCLI，产品 examples/unitys/miniwow，唯一 Unity 工程为产品下 client。使用最新 pwsh.exe。先读根及产品 AGENTS.md、产品 skills/miniwow-project/SKILL.md、根 skills/oathx/development-rules/SKILL.md、skills/oathx/references/development/README.md 和实际相关 CONFIGURATION、SYSTEMS、FRAMEWORK 章节及适用模块技能。Unity 实现前执行源码漂移检查，实际阅读参考方法、目标框架重载、成功调用、失败及清理路径，过期结论先审阅，不直接刷新基线。

实读产品 tools/development-tasks/ 下 DEVELOPMENT-WORKFLOW.md 全文，特别是 2026-12-16 章节快测与基础玩法同步开放规则，以及 README.md、SYSTEM-DEVELOPMENT-ROADMAP.md、CHAPTER-CAPABILITY-PLAN.md、chapter-task-capabilities.csv。先核 HEAD、用户修改、当前 Unity 操作者和已批准差异。使用 tasks-db.mjs --check、--ready 和 --get 核对 MW-025、048、049、050、055、056、076、053 的实时定义、依赖、进展和轮次。保护已有成果。

读 tools/mainline-chapters-15-26/ 的 DELIVERY、ROUNDS、ECONOMY、SOURCES、末档和恢复索引，tools/continuous-01-14/INPUT.md，tools/task-dialogue-guide-foundation/ 下 DELIVERY、DEFERRED、SAVE、GUIDE 及 matrix，核已有主线、兄弟对话、场景、计时、经济、背包、属性、战斗、存档及用户档保护实现。

规划时 HEAD 92f520fa。MW-048 已 ready，直接前置 MW-025 已 done。MW-055 和 046 已用完联合 10/10，仍 blocked，不阻塞本单独立开发。第 26 章 62610 已实领，重启后无后继。已有 R10 辅助测试末档索引 client/Library/GameCLI/MW055-R10/20261216-135621-c287b33f/checkpoints/00034.json。先核其原始路径、哈希、父链、已扣未确认事务和实际可加载状态，仅限受保护隔离测试接续。这个起点属于辅助链，不能宣称自然新档已贯通前 26 章。不要重跑前 26 章、擅自改写旧单状态或将测试档覆盖用户原档。

二、实际核查原版业务

开发者及独立验收者分别实读 research/code-study/managed/decompiled/HotUpdate/Zombie 下 ManorProxy.cs、ManorGameMode.cs、ManorResourceEntity.cs、UIManorMainView.cs、UIManorResourceCom.cs、UIManorResDetailView.cs、UIManorResWorkerView.cs、UIManorResRefreshView.cs、UIManorQueueView.cs、UIManorRecallView.cs、UIManorRewardView.cs、UIManorUpLvView.cs、UIManorLvDetailView.cs 及实际启用的工人、疲劳、属性、资源提示和奖励页面。核 UIMainView、TaskProxy、GuideManager、ConversationManager、功能开放、背包、英雄属性、战斗消费者、zfoocs 协议、通知与错误路径。区分本领地采集、他人领地抢夺、协助、村庄与普通地图探索，不混用相似类名或结算。

重点核 AuraProxy、UIAuraMainView、UIAuraCom、UIAuraResourceBubble，以及 BlessProxy、UIBlessMainView、UIBlessCom。原 tbfeatureunlock 1022 Aura 的名称为“祝福”，与 1058 Manor 同以 62701 为门槛。另有 1003 Bless 以 60101 为门槛。原任务 63302 条件名 UpBlessTotalTimes，引导指向 Lord/AuraMainPage/AuraCom/upgradeBtn。必须沿 UIManorMainView、入口、实际升级请求、响应、属性和任务更新核实计数来源。不能按英文名将两个系统合并，也不能因引导指向就推断服务器计数公式。

实读 research/config-study/tables/ 下 tbmanorglobal、tbmanorfunction、tbmanorlv、tbmanorresource、tbmanorworkers、tbmanorworkerquality、tbmanorworkerfetter、tbaura、tbblesslv、tbblessrank、tbfeatureunlock、tbtask、tbchaptertask、tbtaskunlock、tbguidetask、tbguidetrigger、tbconversation、tbitem、tbattribute、tblanguage 和实际引用表。复核原表数量和单位，当前静态参考为 481 行领地资源、100 行领地等级、21 行工人、5 行领地功能、8991 行 Aura。全表映射和实跑范围分列。核原 FairyGUI Main、Manor、Lord 等组件、图集、地图、动画、工人模型、粒子和动态资料。缺原件优先用项目已有资源索引、拉包、恢复及解码工具，不能自创布局或用替代品冒充原版。

核清原始配置、客户端可证行为、服务器独有规则及已批准本地差异。特别是初始领地与工人来源、资源点分布、首次引导资源点、刷新、产量和耗时公式、疲劳、召回、离线结算、任务次数与属性作用对象。确实缺原依据且决定产品结果时，将证据、可选方案、建议和影响集中一次询问，继续不依赖该决定的工作。不擅自接入真人服务，不伪造玩家、社交协助、广告、付费或运营权益。

三、接通第 27 章首段

1. 当前第 26 章末位 62610、NextChapterID=0。正式配置 26→27。第 27 章本次只派发原数组前两项 62701→62702，NextChapterID=0。保留 62703～62708 及以后原始定义和顺序，不提前派发。若现场已有更新，先核实，不能倒退。同步 Excel、导表、运行时配置及现有章节校验器，保留原完整数组对照与将来扩展能力。
2. 验证原第 26 章已全领、未全领、待领及升级加载的真实衔接。核 InstallTasks、RestoreSnapshot、AdvanceCompletedChapter，旧进度、激活基线、已领及经济收据不丢不重发。第 27 章两项全领后完整重启不再重复派发，未来扩展同章时能补齐后续项。
3. 62701 与兄弟对话。核 FinishTalk、1000040、原组 3050 和节点 3050001，复用雷恩场景、立绘、导航、会话与真实业务提交。防止误播先前 60321 或 61501。核对取消、重复点击、重入、延迟回调、完成及手领 70001×10。按原资格判断核实际触发时点，处理领地与祝福开放、连续提示、入口刷新和重启。其他同门槛功能保留原表边界，不能借此自动实现秘境、分享等无关系统或开出空页面。
4. 62702 去领地采集 1 次资源。核 ManorHasGatheredResource、EmptyCondition、目标 1、引导 1058001 和原奖励 81001×3。通过真实采集结果按原语义更新，任务领奖和采集收益分别核算，不用打开页面、选中资源、点派工或播放完成动画冒充到账。核提前采集、完成待领取、失败、中断及重启。

四、完整领地机制

1. 主城 WorldBtn、领地进入和返回、原场景、资源点位置、地图视角、点击区域、资源图标、数量、品质、倒计时、忙闲与提示。核本人与其他领地状态、按钮排序、解锁条件、页面栈和资源生命周期。验证重复进出、列表复用、异步加载取消和迟到回调，不能用静态地图代替真实业务。
2. 核领地创建与升级、等级限制、工人来源和承载、资源点级别、数量上限、刷新条件和消耗。查各字段真实用途，包括 ResourceLimitLevel、BuyWokerLimit、WorkerMaxLv、NeedItem、NeedItem2、DropItemNum、SpeedWeight、MaxWorkerCount、ResMax、ResProtect、FreeRefreshInterval 和 StopRefreshOfflineTime。按真实条件实现本系统必需的初始状态、成长、资源刷新及入口。不能仅为引导硬编码 res_3 的永久产物或伪造工人。
3. 工人管理与派工。核工人实例、身份、数量、已占用、可用性、属性、品质、速度、人数、疲劳及实际生效的天赋或羁绊。按原版实际调用还原手选、一键选择、取消、确认、派工、移动、到达、工作、返回、队列、召回、完成和反馈。核 RequestSetWorkersTest、RequestCarryResource、ManorCollectRequest/Response、RequestQueue、RequestRecallWorker、RequestRecallQueue 的调用关系，区分预估与提交。核多人同点、同工人重复派遣、过期目标、资源不足、刷新与采集并发、最后一份资源和取消后的释放。
4. 计时、产出与保存。按原证据核时间起点、产量、消耗、结算及回收，在线、关页、离线和完整重启按同一时间口径恢复。核时钟回拨、前跳、跨期、已到期未处理和批量到期。明确每个资源点、工人、队列、时间和唯一业务收据的所有权。用已有存档与经济事务保证扣费、资源余额、工人状态、采集收益、任务观察原子一致。退出、失败、重入及迟到响应不得重复结算、丢失资源或永久占用工人。动画和每帧刷新不能成为重复记账来源。
5. 领地祝福。核 AuraInit、AuraProxy.Upgrade、AuraUpgradeRequest/Response、UIAuraCom.OnClickUpgradeBtn 和属性计算消费者。查 Level、Stage、Star、StarLv、StageLv 及 TbAura.Data(Level+1) 的边界，核 UpgradeNeed 全部消耗、UnlockNeed、AddAttribute、等级上限、提示、动效及红点。至少覆盖两个连续等级、有多项材料的扣费、余额不足、重复点击和完整重启。查各材料真实产出与领地采集关系，不能假定所有资源均由采集产生。验证属性实际进入原目标对象及战斗或经济计算，给出升级前后可核数值，重复进入不叠加，不回写冻结战报。
6. 只实现本次采集、成长和祝福必要的消费者。为后续秘境、战役、抢夺、助威保留清晰的数据来源和接口，不提前实现这些玩法或用假按钮、假结算冒充接入。

五、任务观察和引导

逐行核主线全部 ManorHasGatheredResource、ManorGatherResourceTimes、UpBlessTotalTimes 的参数、激活时点和成功收据。核 62702 首次采集与 62809、63011、62907 等 TwoParamCondition(-1,0) 的差别，不能把历史首次标志直接当作每次任务的完成记录。核 63302 升级 30 次祝福的实际累计口径。覆盖匹配与不匹配、取消、部分结果、重复通知、旧档和重启。复用 TaskSystem、VillageTaskObservations、TaskGuideRunner。任务 ID 只用于定位，禁止任务专用业务分支。

按原表核以下链路，确认每个目标有实际页面和可交互对象。
- 1058001～1058007，ShowMain → Main/MainPage/WorldBtn → Wait(0.8) → Manor/ManorMainPage/sceneCom/res_3 → Manor/ManorResDetailPage/defendBtn → Manor/ManorResWorkerPage/oneUpBtn → sureBtn。
- 1071001～1071002，ShowMain → WorldBtn。核后续采集的实际操作，不凭首条链补造后继。
- 1061001～1061005，ShowMain → WorldBtn → Wait(0.8) → Manor/ManorMainPage/leftFuncList/0 → Lord/AuraMainPage/AuraCom/upgradeBtn。

核弱引导、实际射线、动态索引、遮罩、等待、目标尚未就绪、页面重开、取消替换、清理和输入恢复。对 28、33 章以后未派发任务，从当前已开放页面验证机制，条件隔离检查与未来主线实点联验分开。不得提前开放后续章节。

六、正式配置和独立验收

正式配置统一数字 ID、Excel 源表和官方导出生成流程。使用正式原生工具制作资源、绑定及预制，不手写生成代码、bytes 或 Unity YAML。只补本次实际需要的资源与 Shader，不扩大无关铺量。必要机制和消费者在本系统开发，不推给集中配表。

主 Agent 统一集成，安排与实施者分离的独立验收者，分别核业务账本、原界面与动态、代码架构和存档恢复。Unity 仅一名操作者。按最新流程保护用户全档及完整原生命名空间双镜像。开跑先核未完成交易、招募、战斗和历史回执，先处理真实顶层弹窗。仅在隔离副本上按已有快测授权补资源和已正式接入且资源就绪的缺少英雄，记录前后哈希、增量及逐字段差异。不得直接增加领地工人、改任务、角色状态、激活基线、时钟、概率、战果或收据。采集产出和自然经济必须有真实事件。自然、辅助、历史与隔离证据分开。

正式交接前集中验证工具链、合法起点、页面就绪、真实射线、DTO/Int64、两个页面录制更新、磁盘、封片、异常清理和完整重启。复用 start_capture/finish_capture MP4，以原片 PTS 对照真实业务节点，慢取证移出短窗口。不得扩展无关通用工具，不边正式验边修工具。

至少走通第 26 章全领合法接续 → 62701 导航与雷恩对话 → 手领及解锁 → 62702 前往 → 世界入口 → 实际资源点 → 选择与确认派工 → 真实采集计时和结算 → 资源入账 → 主线手领 → 完整重启。另核在途重启、重复采集、手动与一键派工、召回、失败拒绝、余额和工人恢复、祝福升级及效果、生效后重启、退回主城。无合法前置时查明阻断，继续其他可执行用例，不伪造通过。

执行正式代码检查、架构检查、Unity 编译、Console 及人工复核。1080×1920、1080×2400 和安全区代表实点，2160、2340 快核几何。重点核安全区内收、全屏背景和遮罩、地图点击、倒计时、采集表现、收益提示、列表、祝福反馈与返回时输入。

本系统所有相关部分共用一份唯一轮次台账，先核已用次数，最多 3 轮含首轮。每个冻结候选一次整批交接，跑完全部可执行项。普通问题继续其他用例，已确认阻断不反复验证。产品失败、工具失败、业务未验及缺证分列。整批结束集中修复，下一轮仅复验失败、未验及受影响项，复用已通过未变化证据。通过立即结束，达到上限安全收尾，不换编号追加。异常或取消也要封片、停用、逐值及哈希精确恢复。最终 Unity 停止且未暂停，无活动测试备份或录制进程。

七、交付

统一交付至产品 tools/manor-resource-system/，包含实际实现、原方法和配置字段、批准差异、资源点与工人、时间及结算契约、祝福来源和属性实效、任务与引导矩阵、第 26→27 章接续及旧档恢复、各轮候选耗时与集中修复、独立结论、CLI/MP4/恢复索引、剩余阻断与后续接口。敏感存档与大体积原片按项目规则留在本地忽略目录。

根据实际证据更新 MW-048，向 MW-049、050 仅追加本次对应部分证据，向 MW-056 留下第 27 章接续说明。执行数据库检查和回读。必要消费者、独立验收或用户档恢复未通过时不签整单 done。保护用户已有修改，不自动 Git 提交、推送或发布。完成本系统后停止。
```
