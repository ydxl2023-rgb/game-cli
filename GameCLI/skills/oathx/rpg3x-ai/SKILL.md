---
name: rpg3x-ai
description: RPG3X 项目中处理 Home 怪物进村、索敌、追击抖动、自动施法、摇杆接管及重登恢复。
---

# 怪物与主角 AI

以 `examples/unitys/rpg3x` 为产品根。先读 [工程约定](../../../examples/unitys/rpg3x/AGENTS.md)，涉及 C# 时遵守 [开发规范](../development-rules/SKILL.md)。旧 Lua 工程只读。历史记录与当前实现冲突时，按用户最新约定和实际源码核对。

## 定位

从 HomeVirtualWorld.AI.cs 检查 InstallMonsterAI、MonsterControl、MonsterBehavior 与 AIInput。重登对照新刷怪流程，核对 hasEnteredVillage、HP、注册位置、敌友、技能时间线与运行时 AutoCast。

## 实施

Home 入侵怪物出生和读档后直接锁定设施表 Function 为 Well 的水井。仅靠近不转火。每只怪按英雄对自身造成的实际生命损失独立累计仇恨，优先攻击检测范围内仇恨最高的存活英雄，同值取较小 actorId。追击中可切换，施法结束后再选。死亡和超距清除，无仇恨时回水井，水井被毁且无仇恨时，改攻离水井最近的存活建筑，重建共享流场；建筑全毁时新怪向水井遗址集结并沿途索敌。验证读档时水井 HP 为零及行进中目标被毁两条路径。重登重新累计。回归用 tools/home-navigation/WellProbe.cs。守卫仍在 NPC 间巡逻，远征遭遇战独立。普通索敌按 propAI.DetectionRadius 和目标类型选最近合法目标。建筑按可攻击边界量距。追击避免每帧重复寻路。AIMaster 方向输入优先，松开后恢复自动索敌。医生类技能按目标规则检查伤员。

## 验收

用存档副本重登，记录实际技能开始、Hit 帧和目标 HP。对比新刷怪、死亡移除、目标丢失和跨建筑追击。可参考 tools/facility-repair/MonsterResumeProbe.cs，其三怪断言只适用于对应样本。

按需查阅 [monster-ai](../../../examples/unitys/rpg3x/migration/modules/monster-ai/README.md)、[auto-combat](../../../examples/unitys/rpg3x/migration/modules/auto-combat/README.md)、[chase-stability](../../../examples/unitys/rpg3x/migration/modules/chase-stability/README.md)、[death-navigation](../../../examples/unitys/rpg3x/migration/modules/death-navigation/README.md)。
