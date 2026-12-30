---
name: rpg3x-director
description: RPG3X 任务导演。用于 propTaskDirector 规则、任务派发与优先级、主线确定性、空闲补位、夜间值班、临时抢占与恢复、重复派发和玩家统计接入评审。
---

# 任务导演

以 `examples/unitys/rpg3x` 为产品根。先读 [工程约定](../../../examples/unitys/rpg3x/AGENTS.md)，涉及 C# 必须遵守 [开发规范](../development-rules/SKILL.md)。以下源码路径相对 `client/Assets/Scripts/Systems`。

## 主线确定性优先

**任务导演不能破坏主线剧情的确定性。** 同一章节配置、世界事实和玩家操作下，主线前置、顺序、结算、奖励和解锁必须一致。所有导演规则只在当前没有可执行任务或处于 Idle 占位时派发，每次最多一条任务链。禁止临时插队，禁止用 Interrupt 或优先级绕过空闲判断。实际缺货与到达的顾客订单允许先投信，等待空闲再派发。恢复时重新检查开放条件和当前进度。

当前 `Director/DirectorStatistics.cs` 从存档事务和世界快照建立派发条件。不得用 GM 诊断、真实时钟、帧率或玩家弱项替换这些条件。若将来明确接入 [玩家统计](../rpg3x-statistics/SKILL.md)，只能在导演已允许空闲派发且已筛选合格的 Errand 中调整选择。无样本沿用原策略。禁止影响资格、紧急事件、主线或战斗随机序列。

## 先判断能否纯配置

按 [任务工作流](../rpg3x-tasks/SKILL.md) 拆出触发、开放条件、执行、结算和恢复。对照 [现有调度案例](../../../examples/unitys/rpg3x/migration/modules/task-system/director.md)，先列出可复用的配置行和能力缺口，按 [Excel 工作流](../rpg3x-excel/SKILL.md) 修改并检查导出。

| 问题 | 检查位置 |
| --- | --- |
| 哪些步骤可以出现 | 章节 ID、TaskIDs 顺序、propTask.Parameters 的 openAfter、background、followUps。openAfter 要求前置已领取。 |
| 玩家要做什么 | propTask 的 TaskType 是分类，Condition 是执行行为。Main、Branch、Daily、Commission、Emergency、Idle 不能替代实际派发规则。 |
| 何时派发 | propTaskDirector 的 TaskId、Mode、Condition。表达式先查 DirectorStatistics.Matches 支持的事实。 |
| 谁显示在前台 | 普通步骤用 Parameters.priority。导演规则用 Interrupt 和 Priority。Emergency 标签本身不会抢占。 |
| 能否重复 | 核对任务状态、后续链、failCondition、CooldownMinutes（游戏分钟）、DailyLimit 和 task_dispatch 记录。各 Mode 分支执行顺序不同。 |

缺能力才新增通用条件或执行机制。禁止按具体任务 ID、角色名、章节号或显示文案写分支。给出能复用同一机制的第二个配置案例。

## 分开排查派发与前台选择

1. 在 `LocalServer/DataBaseService.Director.cs` 跟踪 SaveWorld 事务内的 DispatchTasks。记录游戏日和分钟、当前任务、候选、每项被排除的原因和最终写入。沿用 [本地服务](../rpg3x-local-server/SKILL.md) 的事务边界，UI 不直接写派发记录。
2. Once 检查已有任务。Day 有派发记录就跳过，按配置建立任务链，不能仅凭名称假定每日重置。While 条件解除时撤回未领取提醒。Restock 查未完成后续、库存和在产订单。Patrol 靠后检查，避免与本轮已派任务叠加。
3. Errand 仅限空栏或 TaskType.Idle。先排除在途委托及后续、失败条件、未开放、冷却、日限和资源不可达项。本轮未派正式任务且仍允许补位才选一条。多选时避开最近一次，保留存档创建值、游戏分钟和上次规则生成的局部随机种子。无候选允许等待。
4. 在 `Director/DirectorSystem.cs` 核对 Current。按章节和 TaskIDs 遍历，普通链只比较可执行的当前步骤，分数相同保留先遇到者。规则 Interrupt 为 0 时分数为 -1。Errand 和对应后续只在主候选空闲时显示。对照 `Task/TaskEntity.cs` 的前台快照，区分未派发、已派发但等待、已选中但引导失败。
5. 核对 master_tasks、task_dispatch、task_run 和客户端返回快照。区分 interrupted、failed、claimed。重复保存、跨日和重登不能重复发奖或重开已完成的主线。

## 典型场景与验收

- 夜间采购检查 WorksAtNight 和 waitingForNpc。提示休息原因，保留已接邮件，不能提前进入治疗或出院。天亮后恢复原目标。建筑被毁先走缺料和修复引导，不把捡木材算成采购。
- 区分点火提醒和实际刷怪。NightSiegeDue 独立检查夜间、火堆、波次间隔和存活上限。调整巡防时同时核对 propWorldEvent，避免同一空档重复派怪。
- 按 [验证流程](../rpg3x-verification/SKILL.md) 使用隔离存档。至少覆盖主线与委托同时合格、同分、紧急插入后恢复、空闲零个和多个候选、冷却与跨日、NPC 休息、派发后重登。核对每次前台 ID、原进度、领奖次数和派发记录。
- 用相同输入回放零统计和极端统计，比较主线序列、前置、奖励、解锁和随机结果。当前实现连可选派发也应一致。交付时把新增规则、复用实例与实测结果写入调度文档。
