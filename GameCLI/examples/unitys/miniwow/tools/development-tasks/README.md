# Miniwow 开发任务数据库

2026-12-18 用户批准[主线开发验收标准](DEVELOPMENT-WORKFLOW.md)。全量自动检查，按机制代表实测，合法检查点分段复验。开发期不要求同档连续通章。自然经济与成长节奏后期专项处理，Android 真机暂缓。

2026-12-14 [第一批主线三轮结果](../mainline-chapters-01-10/DELIVERY.md)。MW-054 已配置 63 项，唯一有效新档前段 12/63，60114 工具中断。旧档专项到第十章全领并重启。MW-034 两店业务正向通过，交易提示仍有遮挡。两单均未签收，整批三轮已用完，不得自行补跑。后继 MW-078 未开工。以下开工与旧阶段结论保留原时点。

2026-12-14 用户批准调整签收范围。原 10 项按基础功能交付计已完成 10 项。MW-076 按通用机制及已有玩法接入结案，后续玩法分别负责真实接入，MW-057 负责全主线联验。MW-054 复核前六章 41 项，接续第 7～10 章 22 项，63 项按 2026-12-18 标准全量检查并分段验收。60003、60004、60112、60113、60114、60218 按原作明确自动领取，其余手领。61194 为末位置，第十章全部领取后停止。第 11～14 章 33 项另列 MW-078，本次不开启。见[工单拆分与后继前置](../mainline-chapters-01-10/tickets/README.md)。按章节原顺序进入集中配置。开工仅表示可准备首段。每段配置前核实其实际使用的玩法、奖励、页面、引导和资源已验。缺项阻断受影响内容及依赖它的自然推进，不跳关、不在内容批补代码。 MW-074 保留独立工单。下文与此冲突的旧排期和门槛仅作历史记录。

2026-12-14挂机接续准备：下一独立系统为[MW-074完整挂机计划](IDLE-PRODUCTION-SYSTEM-PLAN.md)及[可复制提示词](NEXT-IDLE-PRODUCTION-SYSTEM-PROMPT.md)，[90档原表清单](idle-production-source-catalog.csv)核真实ID/奖励/顺序。每小时原Num、10秒最短领取、16小时累计及余数，首次开放/旧档迁移、分段升级和时钟规则已由用户明确批准；074仍planned，本次只准备文档，不实施Unity。用户自行在现有工作结束后执行，不把性能专项混入本范围。装备已提交`c8ab3fc9`及初步性能`1464eb3c`，但[装备交付记录](../equipment-system/DELIVERY.md)保留第三轮整体未通过及后续专项修复，数据库077尚planned，不能凭提交自动标done或重置额度。以下“下一077”等段落为历史时点；076基础最终签收仍等待真实玩法消费者就绪，不把缺机制留到主线配置。

2026-12-14装备接续：075/018/038已done并提交`6d5fa94c`，原10类基础口径已完成8类。下一项[MW-077完整装备计划](NEXT-EQUIPMENT-SYSTEM-PLAN.md)/[可复制提示词](NEXT-EQUIPMENT-SYSTEM-PROMPT.md)仅建planned，不实施Unity；196原定义、三店三槽、42属性和强化/分解/转售、31打造任务基线及四材限定补给纳入完整基础，六组本地规则已逐项确认。034/051、076与主线内容工单均增加077前置，旧执行状态及证据保留。正式完整工具链前置、整体收齐集中修复、最多3轮且首轮通过即结束继续执行；075的GC例外不自动扩用。

2026-12-14 最新进度。MW-075 [商店与集市](../shop-market-system/DELIVERY.md)已收口。功能、动态 UI、代码与架构通过，用户确认将第三轮的 4 条[旧域 GC 异常](../shop-market-system/GC-EXCEPTION.md)单列。MW-018 和 MW-038 逐项核定完成。下一项为完整装备基础，包含装备转售，尚未启动。下文关于 075 待实施的描述保留为历史记录。

2026-12-14阶段拆分：[任务、对话与引导两阶段计划](TASK-DIALOGUE-GUIDE-FOUNDATION-PLAN.md)已将基础机制和主线内容分开。新增MW-076为基础补齐及独立验收，初始planned；054/055/056/052及057直接依赖076。缺条件/奖励执行/页面/对话引导动作/导航消费者/保存代码必须先在基础系统补齐验收，不能留配表。030仅规划，不替代076交付；已有成果、执行状态与证据保留，本次不启动076或Unity，下一实施仍075。

2026-12-14当前接续：MW-072已按其范围完整通过并done，提交`8d433269`，完整基础口径已交付7项。下一项为[MW-075完整商店与集市计划](NEXT-SHOP-MARKET-SYSTEM-PLAN.md)及[可复制提示词](NEXT-SHOP-MARKET-SYSTEM-PROMPT.md)：交易行18材料六档、集市7商品、金币54等级商品，共79行原商品；三组本地规则已获用户明确批准，39村庄Goods真实消费者、原UI/交易日报/限购刷新和保存均在基础范围。075仅planned，本次未实施Unity。正式验收前集中验证完整工具链；3轮是上限，首轮或二轮全过立即结束。装备转售归后继完整装备基础，不能留资源配表；071/073重复资产和074挂机保持独立，不自动启动。下列旧“下一072/planned”等文字保留历史时点。

2026-12-13当前接续：070英雄基础已独立55项复核通过并done，提交`5ff2d964e`。下一完整基础为[MW-072随机副本/搜索/税金计划](NEXT-RANDOM-DUNGEON-SYSTEM-PLAN.md)和[完整执行提示词](NEXT-RANDOM-DUNGEON-SYSTEM-PROMPT.md)；重复副本资产另列[MW-073](RANDOM-DUNGEON-RESOURCE-ROLLOUT-PLAN.md)，用户明确批准原税页关联挂机独立为[MW-074基础系统](IDLE-PRODUCTION-SYSTEM-PLAN.md)。本次三项只建planned，不实施Unity。所有新本地规则见072第3节，正式批内不边跑边改工具，整体验收整体修复最多3轮。下列旧planned/待验文字按其历史时点解释。

2026-12-13英雄补齐：MW-069原限定范围已done；新增[MW-070基础机制补齐计划](NEXT-HERO-COMPLETION-PLAN.md)和[可复制提示词](NEXT-HERO-COMPLETION-PROMPT.md)，独立列[MW-071逐英雄资源铺量](HERO-RESOURCE-ROLLOUT-PLAN.md)。新工单只建planned，本会话未实施。基础机制未完成不能转配表；用户明确追加本次最多2轮，连同069原3轮合计最多5轮，历史记录不改。071不借资源工单补新机制或重置验收额度。

2026-12-12下一系统规划：MW-069主线英雄系统，见[完整计划](NEXT-HERO-SYSTEM-PLAN.md)及[可复制提示词](NEXT-HERO-SYSTEM-PROMPT.md)。仅建planned，尚未实施；后续串行推进，沿用整体验收整体修复最多3轮、原MP4及真实业务计时要求。用户已批准升星专属片优先、勾选后通用片1:1补差额，未拥有英雄合成只用专属片。

2026-12-12最终交付：MW-067村落建筑69/69、MW-068战斗集结81/81均按约定范围独立三签通过，数据库done。最新入口为[建筑交付](../building-system/DELIVERY.md)与[战斗交付](../battle-system/DELIVERY.md)。以下planned、暂停及待验文字为历史时点；不据此重新实施。原始媒体/存档/编译及研究缓存留本机，正式源码、Assets/meta、源Excel和最终文本证据纳入版本控制。

2026-12-11当前接续：MW-066/041已done，探索candidate18独立61/61、127/127与三类签字通过；完整系统已交付旅店/医院/探索3项。当前新建MW-067村落建筑、MW-068战斗集结两个planned完整系统工单；[共同计划](NEXT-PARALLEL-FOUNDATION-PLAN.md)、[A提示词](NEXT-BUILDING-SYSTEM-PROMPT.md)、[B提示词](NEXT-BATTLE-SYSTEM-PROMPT.md)为最新入口。两个离线worktree已准备，主工程A唯一集成及Unity调度。当前只规划，后文“下一探索/医院”保留历史，勿重复实施。

用户说“继续开发”后，Agent整理下一批范围，必要时提问，再交付可复制到新会话执行的完整提示词，参见[可复用开发流程](DEVELOPMENT-WORKFLOW.md)。规范遵循、功能/UI对照、子Agent协调、独立验收、批量配置和耗时规避均由Agent负责。

创建日期：2026-11-26；规划修订：2026-12-03。任务定义来自原作体验研究，执行状态由数据库维护。当前以首次需要顺序排优先级，按真实技术依赖并行补齐通用能力，再分批集成验收；原始建档说明不代表当前尚未开发。

2026-12-09医院交付接续：完整MW-065已独立48/48通过并done，旧MW-019/MW-020按各自原定义另行验收done，见[医院交付](../hospital-system/DELIVERY.md)。完整原档已恢复、Unity停止，任务定义check65项missing/changed/dangling均为空。下列“下一系统：医院”及启动提示词保留为本轮规划历史，不应再次实施医院；本轮到医院结束，下一范围待后续明确请求再查实时数据库与证据。

## 文档分工与执行入口

| 文档 | 维护内容 |
| --- | --- |
| [完整系统需求路线](SYSTEM-DEVELOPMENT-ROADMAP.md) | 2026-12-10接续及历史基线、系统完整交付边界、原工单归属及进入集中配置的门槛；替代跨系统能力凑批 |
| [任务、对话与引导两阶段计划](TASK-DIALOGUE-GUIDE-FOUNDATION-PLAN.md) | A：076基础补齐与独立验收；B：054/078/055/056/052内容配置及057最终功能验收，缺机制先退回基础 |
| [完整装备计划](NEXT-EQUIPMENT-SYSTEM-PLAN.md) / [提示词](NEXT-EQUIPMENT-SYSTEM-PROMPT.md) | 077三店三槽/制造强化分解转售/42属性/来源和计数基础，六组批准规则及统一验收矩阵 |
| [下一系统：完整区域探索](NEXT-EXPLORE-SYSTEM-PLAN.md) / [启动提示词](NEXT-EXPLORE-SYSTEM-PROMPT.md) | 2026-12-10接续：旅店/医院已交付，MW-066完整探索、实际HP及显式死亡恢复依赖；实现全程核原代码/配置 |
| [医院完整系统计划](NEXT-HOSPITAL-SYSTEM-PLAN.md) | MW-065已交付；保留2026-12-09原规划、批准规则和历史边界 |
| [开发流程](DEVELOPMENT-WORKFLOW.md) | 从“继续开发”到交付新会话提示词，以及实施、验收和耗时控制 |
| [能力规划](CHAPTER-CAPABILITY-PLAN.md) | 原作任务归类、能力缺口与章节配置批次；统计注明日期 |
| [并行计划](PARALLEL-PLAN.md) | 技术依赖、共享资源和章节集成安排 |
| [tasks.json](tasks.json) | 工单范围、依赖和验收定义；执行状态查询数据库 |
| [多人批次概览](NEXT-BATTLE-PLAN.md) | 该批范围及详细流程、完整提示词的入口；不代表下一轮仍应执行同一批 |

每次规划先查询下述数据库入口，核对正在执行的工作及实际交付。本文不重复维护实时planned/done清单；历史计划和验收报告保留各自的范围与日期。

编号用于稳定标识，不代表严格顺序；执行前用`--get`查询范围，用`--ready`检查技术依赖，再按首次任务需求排优先级。

## 查询入口

复用 GameCLI 现有 PostgreSQL/SSH 连接配置，不复制凭证。独立表为 **miniwow_resources.development_tasks**，与资源 assets、annotations 等表分开。不是游戏运行时 tbtask，也不参与客户端导表。

在 miniwow 根目录运行：

```powershell
node tools/development-tasks/tasks-db.mjs --list
node tools/development-tasks/tasks-db.mjs --list M1
node tools/development-tasks/tasks-db.mjs --get MW-011
node tools/development-tasks/tasks-db.mjs --ready
node tools/development-tasks/tasks-db.mjs --check
```

--ready 只筛选 planned 且依赖全部 done 的任务；不代表待确认事项已解决，也不是自动开发授权。最初31项以planned建档；2026-12-03首次修订为57项，随后并行拆分为63项；新增能力均以planned建档。已有状态和证据保留，不能据规划统计或旧记录直接标done。

## 里程碑与任务

- M0：基线、初始状态、配置、任务/存档、任务UI和场景引导。
- M1：开场、救火、救人、加伦招募及验收。
- M2：医院、生产、探索、免费英雄、旅店与首次关卡闭环。
- M3：第二至六章所需能力增量、章节内容及跨模式验收。
- M4：第七至114章能力增量与全主线配置批次（054含前六章复核）；MW-030负责规划维护。

工单范围、技术依赖、验收条件和交付物统一维护在 [tasks.json](tasks.json)，用 `--get <工单ID>` 查看定义及当前状态。README不再复制完整工单表；原作任务归类见能力规划，执行状态以数据库为准。

优先级和编号不替代真实依赖。玩法任务、开发工单和能力组属于不同统计口径，不能直接互算完成率。

## 存储与维护约定

|字段|职责|
|---|---|
|id / title / milestone / priority / sort_order|稳定工单ID、标题、阶段、优先级和显示顺序|
|depends_on|其他开发工单ID，不能放原作游戏任务ID|
|original_task_ids|关联原作tbtask.TaskID|
|definition|JSONB完整范围、逐项验收、证据、交付物、待确认事项|
|definition_sha256 / definition_updated_at|本地定义同步校验与更新时间|
|status / assignee / progress_notes|数据库维护的执行状态、负责人、进度|
|completion_evidence / progress_updated_at|验收证据路径与进度更新时间|
|created_at|首次建档时间|

状态：planned → in_progress → review → done；受阻使用 blocked，取消使用 cancelled。恢复后返回适当状态。只有验收条件有当前证据才标 done；依赖为 cancelled 不会视为通过。当前不提供自动派发执行功能。

新定义或修订放入 tasks.json，先 --validate，再 --sync，最后 --check。同步只新增/更新定义，**不覆盖状态、负责人、进度和完成证据，不删除不在种子里的历史任务**；定义未变化时不更新时间。表所有权通过已有schema标记和专属表注释检查。更新定义后应人工检查已完成任务是否需要重新验收，工具不会自动重置状态。

执行状态以数据库为准；tasks.json中的initialStatus只说明建档初始值，不是当前状态。修改状态时同时更新 progress_updated_at，并写明事实。数据库存在额外人工建档工单时 --check 保留它们；依赖数组没有外键，手工编辑应自行核对环和缺失项，正式定义同步已校验依赖无环。

```sql
-- 根据原作任务查开发工作
SELECT id,title,status,milestone
FROM miniwow_resources.development_tasks
WHERE 60001 = ANY(original_task_ids);

-- 搜索描述或验收条件（小规模任务表）
SELECT id,title,status
FROM miniwow_resources.development_tasks
WHERE title ILIKE '%医院%' OR definition::text ILIKE '%医院%'
ORDER BY sort_order;

-- 查看某项验收条件和未决问题
SELECT id,definition->'acceptance' AS acceptance,
       definition->'openQuestions' AS open_questions
FROM miniwow_resources.development_tasks WHERE id='MW-011';

-- 实际开始执行后记录进度；不要仅为了查询就运行
UPDATE miniwow_resources.development_tasks
SET status='in_progress', progress_notes='记录实际开始的工作与证据',
    progress_updated_at=now()
WHERE id='MW-001' AND status='planned';
```

## 来源与验证

- [体验分析](../../research/config-study/PLAYER-JOURNEY.md)
- [章节与导航索引](../../research/config-study/CHAPTER-EXPERIENCE.md)
- [当前运行时规范](../../skills/miniwow-project/references/runtime-conventions.md)
- [资源数据库说明](../RESOURCE-DATABASE.md)

最初建档检查：31个唯一ID；2026-12-03修订并拆分为63个唯一ID，依赖无环且无缺失；同步事务提交前逐项回读定义SHA-256。后续 --check 检查本地定义与数据库一致、缺失任务和数据库悬空依赖。这里的数据库建档验证不等于游戏开发验收。

## 执行资料与前置核查

[多人批次流程](NEXT-BATTLE-WORKFLOW.md)维护本批分工、依赖和验收明细，[执行提示词](NEXT-BATTLE-PROMPT.md)提供引用这些依据的完整启动指令。合法前置、开跑短检及差异复验统一按[开发流程](DEVELOPMENT-WORKFLOW.md)执行；尺寸与切换后交互细则维护在[适配规则](../../research/ui-adaptation/ACCEPTANCE-RULES.md)。批次文档、提示词及派工引用对应章节，只补本批特有要求；更新规范后检查受影响入口，接续执行从当前未完成项继续。

`--ready`检查的是技术依赖；依赖done不证明玩家流程可达，仍须核实合法材料/货币来源、开放条件、资格及操作顺序。
