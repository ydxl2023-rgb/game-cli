# Miniwow 开发任务数据库

创建日期：2026-11-26；规划修订：2026-12-03。任务定义来自原作体验研究，执行状态由数据库维护。当前以首次需要顺序排优先级，按真实技术依赖并行补齐通用能力，再分批集成验收；原始建档说明不代表当前尚未开发。

最新能力盘点与实施顺序见[按能力推进章节的规划](CHAPTER-CAPABILITY-PLAN.md)，机器队列见[capability-priority-queue.json](capability-priority-queue.json)。15组能力中9组有局部实现、6组待开发/专项核验；全主线范围尚无整组通用化签收。


并行安排见[并行开发与集成计划](PARALLEL-PLAN.md)：MW-058～063从前六章父工单拆出能力开发，父工单保留自然集成验收；后期独立能力解除顺序等待，内容批次保留全阶段门槛。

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
- M4：第七至114章能力增量与配置批次；MW-030为现在就可进行的规划维护。

排序先看真实输入依赖，再看首次需要的章节及章内顺序；并行开发与章节自然验收分别安排。已实现子能力直接复用，同一系统的高级功能到首次需要时再补。MW-026保持现有执行范围，MW-027～029转为近期能力补齐与章节验证。新增MW-032～057为21项能力增量、4项配置批次、1项最终验收。

P0保留早期基础项的历史优先级；P1是当前及近期能力缺口，P2为后续能力/内容批次。优先级不替代依赖，也不表示执行授权。754项玩家任务、63项开发工单、15组能力是三种统计口径。

|编号|阶段|优先级|任务|依赖|
|---|---|---|---|---|
|MW-001|M0|P0|校准现有入口与运行时基线|—|
|MW-002|M0|P0|确定新手初始状态与本地规则边界|MW-001|
|MW-003|M0|P0|建立章节、任务、引导配置源表|MW-002|
|MW-004|M0|P0|实现任务状态与领奖事务|MW-003|
|MW-005|M0|P0|实现存档与任务恢复|MW-004|
|MW-006|M0|P0|实现任务栏和章节任务页|MW-004|
|MW-007|M0|P0|实现场景目标和交互气泡|MW-001, MW-003|
|MW-008|M0|P0|实现任务导航与引导节点执行|MW-006, MW-007|
|MW-009|M1|P0|接入开场剧情与首次进入分支|MW-005|
|MW-010|M1|P0|制作火灾村庄与剧情阶段表现|MW-005, MW-007|
|MW-011|M1|P0|实现取水和交易行救火|MW-008, MW-010|
|MW-012|M1|P0|实现旅店与医院连续救火|MW-011|
|MW-013|M1|P0|实现清理横梁和救援|MW-012|
|MW-014|M1|P0|实现英雄接收与加伦招募|MW-013, MW-004|
|MW-015|M1|P0|验收登录至加伦招募体验|MW-009, MW-014|
|MW-016|M2|P1|实现建筑集合与医院修复|MW-014, MW-003|
|MW-017|M2|P1|接入功能开放和入口显示条件|MW-016|
|MW-018|M2|P1|实现商店原料购买与库存|MW-016|
|MW-019|M2|P1|实现医院药剂生产|MW-018|
|MW-020|M2|P1|实现英雄治疗与探索行为|MW-019, MW-014|
|MW-021|M2|P1|实现兄弟对话与两名免费英雄|MW-020|
|MW-022|M2|P1|实现旅店修复、食物和恢复|MW-021, MW-018, MW-016|
|MW-023|M2|P1|定义首战规则与战斗结果接口|MW-003, MW-002|
|MW-024|M2|P1|实现首次关卡与返回主城|MW-022, MW-023|
|MW-025|M2|P1|验收第一章经营与战斗闭环|MW-017, MW-024, MW-015|
|MW-030|M4|P1|维护按任务首次出现排序的能力清单与内容批次|MW-025|
|MW-026|M3|P1|实现第二章收入和常规招募|MW-025|
|MW-027|M3|P1|补齐村庄升级、重复招募与多关卡能力并验证第三章|MW-026, MW-058, MW-059, MW-060|
|MW-028|M3|P1|补齐随机副本、税金与装备交易能力并验证第四章|MW-027, MW-061, MW-062|
|MW-029|M3|P1|补齐装备人数、阵容扩容与关卡配置能力并验证第五至六章|MW-028, MW-063|
|MW-031|M3|P1|验收前六章与跨模式恢复|MW-029|
|MW-058|M3|P1|补齐村庄等级与共用升级事务|MW-025|
|MW-059|M3|P1|补齐常规重复招募与累计统计|MW-026|
|MW-060|M3|P1|补齐多关卡输入与第二关战斗|MW-025|
|MW-061|M3|P1|补齐随机副本与税金事务|MW-060|
|MW-062|M3|P1|补齐装备交易与战斗属性接口|MW-025|
|MW-063|M3|P1|补齐装备人数与阵容扩容|MW-059, MW-062|
|MW-032|M4|P1|补齐区域探索经验与等级能力|MW-025|
|MW-033|M4|P1|补齐建筑通用升级与绿品制造交易|MW-058, MW-062|
|MW-034|M4|P1|接入裁缝与首饰及装备部位扩展|MW-033|
|MW-035|M4|P1|补齐英雄升星与技能属性变化|MW-059|
|MW-036|M4|P2|接入礼包查看入口与真实页面|MW-025|
|MW-037|M4|P2|接入每日任务页面与入口|MW-025|
|MW-038|M4|P2|补齐集市免费商品与限购刷新|MW-025|
|MW-039|M4|P2|接入七日签到与周期奖励|MW-025|
|MW-040|M4|P2|接入成长试炼与进度奖励|MW-025|
|MW-041|M4|P2|补齐探索区域切换与开放关系|MW-032|
|MW-054|M4|P2|配置并验收第七至十四章内容|MW-031, MW-032, MW-033, MW-034, MW-035, MW-036, MW-037, MW-038, MW-039, MW-040, MW-041|
|MW-042|M4|P2|接入竞技场挑战与累计次数|MW-060, MW-063|
|MW-043|M4|P2|接入圣印塔逐层挑战|MW-060|
|MW-044|M4|P2|接入圣印装配与属性生效|MW-043, MW-063|
|MW-045|M4|P2|补齐圣印强化与消耗规则|MW-044|
|MW-046|M4|P2|扩展区域品质副本并接入搜索|MW-061|
|MW-047|M4|P2|接入圣印塔扫荡资格与结算|MW-043|
|MW-055|M4|P2|配置并验收第十五至二十六章内容|MW-054, MW-042, MW-043, MW-044, MW-045, MW-046, MW-047|
|MW-048|M4|P2|接入领地资源点与首次采集|MW-025|
|MW-049|M4|P2|扩展领地采集并接入秘境与战役|MW-048, MW-060|
|MW-050|M4|P2|接入领地祝福与抢夺|MW-048, MW-060|
|MW-056|M4|P2|配置并验收第二十七至四十章内容|MW-055, MW-048, MW-049, MW-050|
|MW-051|M4|P2|核对并接入中后期打造机制|MW-062, MW-033|
|MW-052|M4|P2|分批配置并验收第四十一至113章内容|MW-056, MW-051|
|MW-053|M4|P2|接入末章助威及独立次数口径|MW-050, MW-059, MW-042|
|MW-057|M4|P2|验收全主线能力覆盖与最终章界|MW-052, MW-053|

每项完整定义见 [tasks.json](tasks.json) 或 --get：scope、acceptance、openQuestions、originalTaskIds、evidence、deliverables。原作行为是参考证据，模块职责和本地规则方案遵守项目约定。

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
