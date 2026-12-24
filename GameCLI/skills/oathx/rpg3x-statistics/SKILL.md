---
name: rpg3x-statistics
description: RPG3X 玩家统计与弱项诊断。用于 Home 战斗、任务耗时、引导点击、资源收支采样、统计存档、分析表达式和 GM 数据排查，以及评估统计能否参与任务派发。
---

# 玩家统计与分析

以 `examples/unitys/rpg3x` 为产品根。先读 [工程约定](../../../examples/unitys/rpg3x/AGENTS.md)，涉及 C# 必须遵守 [开发规范](../development-rules/SKILL.md)。以下源码路径相对 `client/Assets/Scripts`。

## 先守住只读边界

**任务导演不能破坏主线剧情的确定性。** 统计只观察已经发生的事实。分析只从数值副本生成诊断文字。不得修改任务、解锁、奖励、战斗难度或随机序列，不得因为 GM 面板打开而改变采样口径。

区分 `Systems/Statistics/StatisticsSystem.cs` 和 `Systems/Director/DirectorStatistics.cs`。前者累计玩家表现，后者提供派发事务所需的世界状态。当前两者没有评分输入通道。涉及自动派发时同时执行 [任务导演](../rpg3x-director/SKILL.md)，不得从统计回调直接派任务。

## 按需求选最小改动

1. 先定义样本、单位、起止事件、排除项、重登语义和预期值。先查 [现有指标](../../../examples/unitys/rpg3x/migration/modules/task-system/player-statistics.md) 和 `Systems/Statistics/AnalysisSystem.cs`。
2. 已有变量足够时，按 [Excel 工作流](../rpg3x-excel/SKILL.md) 调整 `propConst.xlsx` 的 `CONST_PLAYER_STATISTICS`。检查 `history`、`window`、`disengageSeconds`、`hungerWindowSeconds`、`resources` 和 `rules` 的实际导出值。窗口只取已结束战斗，保留量须覆盖所需窗口。
3. 例如诊断反复点击无进展，可配置 `taskClicks >= 5 && taskProgress == 0`。只提示检查引导。未发生饥饿伤害时 `secondsSinceHunger` 为 -1，匹配近期事件要同时检查非负和上限。验证阈值前、等于、超过及零样本。
4. 缺指标才扩展采样、快照和表达式变量。表达式沿用 Oathx.Expression，只暴露数值。避免每帧扫描全场、写库、分配完整历史或执行诊断。

## 采样与存档检查表

| 入口 | 计数约定 |
| --- | --- |
| `Systems/World/Home/HomeVirtualWorld.cs` | 每个 Home 实例独立初始化，固定步长累计在线时间。排除离线、暂停与独立关卡。 |
| `HomeVirtualWorld.Vitals.cs`、`HomeVirtualWorld.Charge.cs` | 从逻辑事件取有效损血、成功嘲讽和击杀。排除建筑、恢复旧阵亡状态和重复死亡。饥饿单列，群嘲按次。队友受击占比不能直接判定丢仇恨。 |
| `StatisticsSystem` | 首次到末次敌对接触计时，达到脱战间隔或团灭才结算。单次接触可能为零秒，不据此判定胜利。 |
| `Systems/Task/TaskEntity.cs`、`HomeWorld.Tasks.cs`、`HomeWorld.Threading.cs` | 读选定的前台任务。只记任务条有效点击，自动刷新不算。逻辑批次完成后 Observe，区分中断、失败和领奖。中断暂停原任务计时，赶路与战斗可重叠。 |
| 资源余额 | 首次只建基线，同批收支按净差记录。逐笔交易需另找交易源。 |

新增持久字段时按 [本地服务](../rpg3x-local-server/SKILL.md) 核对 `Systems/Protocols/Protocols.cs` 的 PlayerStatistics 与 HomeWorldCheckpoint、Capture、`Systems/Master/MasterEntity.cs` 的 CopyWorld、SaveWorld 和 ReadWorld。所有嵌套记录深拷贝。沿用 SQLite 的 player_statistics 与世界快照事务，检查旧档缺字段、重复快照、过期快照，不能把累计值再次相加。

## 验收

按 [验证流程](../rpg3x-verification/SKILL.md) 用隔离存档，记录输入事件、预计计数和实测差异。

- 从空档和旧档加载，覆盖单击、群嘲多目标、团灭、饥饿、任务切走再恢复、同批收支。保存两次、重登两次，确认历史、累计值和当前计时没有重复或清零。
- 在 Rpg3x → GM → 玩家统计与分析核对已完成帧副本。面板关闭仍采样。用构造样本触发和解除规则，确认反复分析没有写操作。
- 同档、同输入、同游戏时间分别关闭和反复执行分析。对比完整任务记录、前台 ID、派发历史、奖励、背包和解锁。任何差异都要定位后再交付。更新指标文档，注明未验证项。
