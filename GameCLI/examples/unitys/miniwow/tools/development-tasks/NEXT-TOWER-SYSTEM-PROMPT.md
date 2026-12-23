# 第三批第二步 · MW-043、MW-047 圣印塔

复制以下完整代码块到新的 Miniwow 开发会话。

```text
继续 Miniwow 工程开发。执行第三批第二步，MW-043 圣印塔挑战与 MW-047 扫荡按同一个完整系统开发、集成和独立整体验收。同步接通第 15 章第 3、4 项及其真实前置、入口、奖励、引导和恢复，正常游戏内可进入、可挑战、可领取。直接完成开发、正式配置、原生资源制作、集成、集中修复及数据库回读。常规技术决策自主处理，不等计划审批。

一、开工与边界

根目录 D:/sv_client/game-cli/GameCLI，产品 examples/unitys/miniwow，唯一 Unity 工程为产品下 client。使用最新 pwsh.exe。先读根及产品 AGENTS.md、产品 skills/miniwow-project/SKILL.md、根 skills/oathx/development-rules/SKILL.md、skills/oathx/references/development/README.md 及相关 CONFIGURATION、SYSTEMS、FRAMEWORK 章节和适用模块技能。Unity 实现前执行源码漂移检查，阅读实际参考方法、目标框架重载、调用和清理路径，过期结论先核对，不直接刷新基线。

实读产品 tools/development-tasks 下 DEVELOPMENT-WORKFLOW.md 全文，尤其 2026-12-16 基础系统与章节入口同步交付的新规则，以及 README.md、SYSTEM-DEVELOPMENT-ROADMAP.md、CHAPTER-CAPABILITY-PLAN.md、chapter-task-capabilities.csv。用 tasks-db.mjs --check、--ready、--get 核 MW-043、047、060、068、042、044、045、055、076 的定义、依赖、进展和轮次。047 依赖 043，按路线图一次交付，先建立塔层通关契约，复用给扫荡，分别按证据结案。核最新 HEAD、用户工作区修改、现有 Unity 操作者、已批准本地差异和当前第 15 章派发边界。

读 tools/arena-system/README.md、ACCESS.md、ROUNDS.md、工具及独立验收结论，tools/continuous-01-14/INPUT.md，tools/task-dialogue-guide-foundation/ 的交付、DEFERRED、SAVE、GUIDE 和 matrix，现有固定关卡、战斗、英雄、装备、经济、背包、引导、存档和适配的实际实现。开工快照显示竞技场有未提交修改，保留并复用当前试炼页签，核验时避免争用 Unity 或覆盖共享文件。MW-042 仍有独立遗留项，不替其签收、追加轮次或顺带全面返工。

二、原版依据与规则

实现者与独立验收者分别实读 research/code-study/managed/decompiled/HotUpdate/Zombie 下 DungeonProxy、DungeonBattleController、UIPlayModeView、UIDungeonMainView、UIDungeonMainCom、UIDungeonDetailView、UIDungeonKeyView、UIDungeonSelectHeroView、UIDungeonBattleView、UIDungeonResultView、UIDungeonSweepView，以及原任务、功能开放、背包、奖励、圣印、引导、弹窗和真实调用方。查相关 zfoocs 请求、响应、错误码、通知、时序与清理。区分 DungeonProxy 的 GroupBattle 和塔战，区分领地秘境、随机副本及 GM 入口。核原 FairyGUI 的 Main、PlayMode、Dungeon 组件、图集、场景、动效、角色、特效和可用原片。缺原件先通过项目内资源索引、原包拉取、恢复及解码工具核实，不能自创布局或用替代素材代签。

实读 research/config-study/tables 下 tbdungeon、tbdungeonchapter、tbdungeonheros、tbglobal、tbfeatureunlock、tbchaptertask、tbtask、tbtaskunlock、tbguidetask、tbguidetrigger、tbbattle、tbitem、tbtotem、tblanguage 及实际引用表。重新核 1410 行塔层、7050 行敌方英雄、5 行章节布局。核 ID、Layer、Heros、FirstReward、Reward、RewardPreview、NextReward、Functions、Condition、Scene、PointType、Dungeon 和敌方等级、星级、战力、属性的实际消费。查清 5 组布局与全部塔层的映射，不能按行数臆定上限或直接按 ID 排序替代配置。

区分原始配置、客户端表现、服务端判定和已批准本地规则。RewardPreview 不直接当实际掉落算法。查首通、重复挑战是否可用、扫荡、掉落数量与概率、钥匙初始值、开始扣费或胜利扣费、失败退出、重试、离线恢复、购买日切和最高层边界。无法从原始依据及既有批准确定的产品规则，集中列证据、选项、建议及影响一次询问，继续不依赖该决定的工作。不得擅自设定数值、免费补发或伪造服务端结果。

三、接通真实章节入口

1. 最新已批准的竞技场入口接到 15-2。保留 61501、61502 的真实进度和领取结果，按原顺序扩为 61501 → 61502 → 61506 → 61507，第 15 章 NextChapterID 保持 0。保留 61505 定义，待下一步圣印装配与强化系统实现后再派发。若现场已有进一步合法进展，先核对，不倒退。同步更新真实 Excel、相关章节校验器、导表和加载检查，不能弱化顺序与覆盖断言。
2. 15-3 任务 61506 要求 PassedBattleId(102001)，通关致命矿井第一关矿口营地，引导 1004049，原奖励 70001×2000。核现有地图、区域、关卡、队伍、资源、实际胜利和领奖。补齐本次必需的同类型配置和资源，确保正常进入。这是通关条件，不能按集结、进场或失败完成。
3. tbfeatureunlock 1040 RunesTower 按 61506 开放，原表名称“符文之塔”，主线称“圣印之塔”。按原语言、方法及入口映射核实际达成与已领时点、解锁弹窗、Function_7 和试炼入口。避免误用 61507 之后开放的圣印装配功能。现有竞技场入口、索引、返回、遮罩及安全区不得回归。
4. 15-4 任务 61507 要求 ClearDesignatedDungeonChapter(10001)，实际通关第 1 层后手领 610102×1。核原物品 AutoUse 和 GiveTotemEffect(DefId=10102,Num=1)。本次先落实真实发放所需的最小圣印实例、归属、库存、持久收据及恢复契约，与 MW-044 共享一套正式数据。不得吞奖、仅存占位道具或假装已装配。不能可靠发放时整笔不得误签成功。圣印完整装配、卸下、强化及属性系统归下一步 044、045，不扩展本单为第二套玩法。
5. 验证第 15 章原有两项已领、待领取、进行中旧档和后续新进入该章的合法接续，核 RestoreSnapshot、InstallTasks、AdvanceCompletedChapter 对缺项实例化、顺序、进度与历史收据的处理。旧档不清空、不补造进度、不重复发奖。上次竞技场改用户本机存档的授权不能沿用。本次不得改写用户真实进度、直接改档、使用 GM 伪造通关、调整时间或强制开放。优先使用最新合法存档的受保护副本，经正常游戏流程推进。明确区分历史调整档接续与自然新档连续通关。

四、完整机制

1. 试炼页、塔主界面、地图与当前层、楼层详情、敌方与奖励预览、历史进度、下一奖励、锁定与最高层、挑战、钥匙与扫荡入口。还原滚动定位、列表复用、按钮态、提示、红点、转场、返回和重进。核全屏底板与遮罩铺满、可交互控件按安全区内收。
2. 钥匙及购买。核 tbglobal.DungeonBattleNeedItem 的 70047×1 与 DungeonBattleStamina。当前表 Limit=10、RefreshTime=3600、RefreshNum=1、CostItemID=70008、CostItemNum=100、DayBuyLimit=10、OnceBuyNum=1。按实读调用核单位和适用条件，分别确认挑战与扫荡消费、恢复上限、超额、购买、合法集市来源、跨日、离线、时钟回拨、重启和重入。保持与其他系统收入及扣费独立。
3. 阵容与挑战。核 EnterDungeonSelectHeroView、DungeonBattleGetHero、DungeonBattleSelectHero、EnterDungeonBattle、FinishDungeonBattle、QuitDungeonBattle 及回调。手动选人、快捷上阵、撤换、阵容保存与校验、队伍顺序、英雄资格、敌方属性、真实技能和胜负复用已有战斗底座，防止属性双算。还原战斗加载、角色动作、特效、伤害、血条、倍速、退出、返回、结果和资源清理。不照搬竞技场或集结副本特有扣费、税收及掉落。
4. 通关与奖励。查清 curDungeonId、响应 dungeonId、已通关层、当前挑战层和最终层哨兵。原 FinishDungeonBattle 胜利追踪使用 ack.dungeonId-1，结合真实协议和原表验证，不能把下一待战层误记为已通关。奖励预览、首通、扫荡和主线任务奖分账。塔首次 10001 的 FirstReward 为 70008×10，须与 61507 圣印奖独立核对。挑战标识、扣费、胜负、通关、掉落、奖励入库、任务观察和重启恢复一致，重复提交、迟到响应、退出、中断及完整重启均不得复制收益。
5. 扫荡。核 UIDungeonSweepView.OnShow、OnNumChanged、OnClickSureBtn、DungeonProxy.RequestSweep。原页按 curDungeonId-1 展示奖励，按持有量和单次成本计算上限，UI 最小显示 1 不代表资格成立。核首次未通关、当前可扫层、加减、滑条、数量舍入、余额变化、确认、取消、资源不足、批量实际扣费、到账、连续刷新和重启。扫荡不能伪造首次通关。核一次批量操作与任务次数的真实换算。
6. 主线与引导。复核 22 个 ClearDesignatedDungeonChapter 位置和 1 个 SweepDungeon 位置。代表包括 61507 首层、62001 第 5 层、62201 第 10 层、62601 第 15 层和 62602 扫荡一次。按实际关卡参数与真实收据通用匹配，核既有通关、错误层、失败、取消、重复和批量观察。禁止任务 ID、塔层 ID 专用逻辑。
7. 逐节点实读 1035001～1035005 首次挑战、1035006～1035009 后续挑战、1054001～1054004 扫荡。核 Main/MainPage/Tabs/2 → PlayMode/PlayModePage/list/1/enterBtn → DungeonMainPage 的 challengeBtn 或 sweepBtn → DungeonSelectHeroPage 的 quickBtn、startBtn 或 DungeonSweepPage 的 sureBtn。区分已有阵容与首次快捷上阵。验证实际按钮、滚动、射线、遮罩、输入恢复、取消替换、迟到回调和对象生命周期。只接通当前第 15 章前四项，后续任务提供已验证的通用契约。第 26 章未派发不影响本次从真实塔页验证扫荡。

五、配置与资源

正式配置采用数字 ID、Excel 源表和项目官方导表、生成、加载流程，资源和预制用正式原生工具。禁止手写生成代码、bytes、Unity YAML，禁止硬编码后备值。全量核原表行、引用和机制类型，实跑选择合法有代表性的楼层，至少两个楼层无需专用代码即可连续切换。全量表验证与实际打通层数分开报告。只补本系统需要的模型、地图、图标、动作、特效及 Shader，避免无关资源铺量。不能将新增机制留到 MW-055 配表。

六、独立整体验收与安全

主 Agent 统一集成，安排与开发者分离的独立验收者，Unity 始终由唯一操作者控制。先读 tools/continuous-01-14/INPUT.md，将首充等顶层自动弹窗识别和真实关闭放在进入后等待主城输入之前。正式验收前集中验证工具链、合法起点、真实射线、页面就绪、DTO/Int64、业务收据、完整重启、录屏、正常封片和异常恢复。复用 start_capture/finish_capture MP4，原片 PTS 对照真实业务节点，慢取证移出短窗口。不得边验边修工具或另建通用框架。

目标自然链为合法 15-2 接续 → 61506 前往 → 102001 实际通关 → 领奖并确认塔开放 → 61507 前往 → 试炼 → 圣印塔 → 快捷上阵和真实出战 → 首层获胜 → 塔奖与主线奖分别到账 → 圣印真实入库 → 完整重启 → 下一层实际挑战 → 扫荡及再次重启。补验失败、取消、未通关拒绝、资源不足、购买、单次和多次扫荡、重复输入、恢复和返回竞技场。无法合法到达时先查实际阻断，继续独立用例。隔离逻辑、历史档、自然操作和未验证路径分列，不可互相冒充。

执行代码检查、架构检查、Unity 编译、Console 与人工审查。独立验收功能账本、原 UI 与动态、规范架构、存档安全及迁移。1080×1920、1080×2400 和安全区代表实点，2160、2340 快核几何，尤其检查切换安全区后的全屏背景、遮罩和底层穿透。

MW-043、047 同一系统共用唯一轮次台账，按最新流程核已用次数，默认最多 3 轮含首轮。每候选一次冻结整批交接，跑完所有可执行项，普通缺陷继续无关用例。产品失败、工具失败、业务未验、缺证分别记录。整批结束集中修复，只复验失败、未验和受影响项，复用既有有效证据。通过立即结束，达到上限停止，不换号重置。每次实跑保护当时最新用户全档和完整原生命名空间双镜像，异常或取消也须封片、停用并逐值及哈希精确恢复。最终 Unity 停止未暂停，无活动备份和录制进程。

七、交付

统一交付到产品 tools/tower-system/。提供实际实现、源表与官方导出、原方法字段和批准差异、全部塔层与敌人引用、实际通关及扫荡范围、入口任务和引导矩阵、奖励入库与 MW-044 接口、旧档恢复、每轮候选耗时与集中修复、独立结论、原始 CLI/MP4/恢复索引、缺陷及后续联验项。敏感存档和大体积原片只留本机忽略目录。

按证据更新 MW-043、047 并回读，必要时给 044、055 留接口与待验记录，不代签其他系统。未完成必要真实消费者、独立验收或全档恢复时不得签整单 done。保护已有修改，不自动 Git 提交、推送或发布。交付后停止。
```
