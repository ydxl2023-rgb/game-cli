---
name: rpg3x-timeline
description: RPG3X 项目中配置日历、昼夜、四季、周期事件、随机刷怪与断点恢复。
---

# 世界时间与事件

以 `examples/unitys/rpg3x` 为产品根。先读 [工程约定](../../../examples/unitys/rpg3x/AGENTS.md)，涉及 C# 时遵守 [开发规范](../development-rules/SKILL.md)。旧 Lua 工程只读。历史记录与当前实现冲突时，按用户最新约定和实际源码核对。

## 定位

查 propConst 的 CONST_HOME_RUNTIME 和 propWorldEvent。realMinutesPerDay 表示现实几分钟对应游戏一天，当前 8 分钟。新档的 startSeason 由 CONST_HOME_RUNTIME 指定，当前为 Autumn。已有存档直接恢复 elapsedRaw，零值也属于有效检查点。逻辑经过时间推日历，表现消费时间帧。

## 实施

按年月日时、季节与条件注册事件，WorldEventUtility 限定动作签名。入侵按游戏时间每 3 小时调度，世界随机状态选择职业和可达点位。同步恢复时钟、事件水位、随机状态、存活怪物与建筑 HP。

## 验收

覆盖跨日、季节、暂停、重登不重复触发、下一波仍触发。相同种子比对职业与点位，调整日历速度不改战斗步长。

按需查阅 [world-time](../../../examples/unitys/rpg3x/migration/modules/world-time/README.md)、[world-events](../../../examples/unitys/rpg3x/migration/modules/world-events/README.md)、[monster-ai](../../../examples/unitys/rpg3x/migration/modules/monster-ai/README.md)。
