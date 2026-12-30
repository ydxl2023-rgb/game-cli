---
name: rpg3x-ai
description: RPG3X 项目中处理 Home 怪物进村、索敌、追击抖动、自动施法、摇杆接管及重登恢复。
---

# 怪物与主角 AI

以 `examples/unitys/rpg3x` 为产品根。先读 [工程约定](../../../examples/unitys/rpg3x/AGENTS.md)，涉及 C# 时遵守 [开发规范](../development-rules/SKILL.md)。旧 Lua 工程只读。历史记录与当前实现冲突时，按用户最新约定和实际源码核对。

## 定位

从 HomeVirtualWorld.AI.cs 检查 InstallMonsterAI、MonsterControl、MonsterBehavior 与 AIInput。重登对照新刷怪流程，核对 hasEnteredVillage、HP、注册位置、敌友、技能时间线与运行时 AutoCast。

## 实施

Home 入侵先检查任务和刷怪组。DefendVillage 的 raidBuildingId 优先于 propWorldSpawn.TargetBuildingId，两者均为 propBuilding.ID。0 表示继承上层默认规则。指定目标的怪物各自保存指令，禁止切换全村流场来改变单波目标。仅攻击共享目标时走共享流场，其他目标走可达的建筑攻击点。同步核对 world_monsters、WorldMonsterCheckpoint、MasterEntity.CopyWorld 和 Home 读档，旧防守波次由任务配置恢复目标。示例见 migration/modules/task-system/director.md。

仅靠近不转火。每只怪按英雄对自身造成的实际生命损失独立累计仇恨，优先攻击检测范围内仇恨最高的存活英雄，同值取较小 actorId。追击中可切换，施法结束后再选。死亡和超距清除，无仇恨时返回指定建筑。未指定或目标被毁时，优先生命之泉，其次是离泉最近的存活建筑。建筑全部被毁时向泉的遗址集结。重登重新累计仇恨。验证两个不同目标的波次并存、目标被毁后改攻、修复后重新进攻及读档。守卫仍在 NPC 间巡逻，远征遭遇战独立。普通索敌按 propAI.DetectionRadius 和目标类型选最近合法目标。建筑按可攻击边界量距。追击避免每帧重复寻路。AIMaster 方向输入优先，松开后恢复自动索敌。医生类技能按目标规则检查伤员。

## 验收

2026-12-29 用户确认的战士坦约定覆盖原先仅按伤害积累仇恨的限制：持盾首领/同伴在当前可攻击的参战目标中，优先让所有未被自己有效命中过的敌人各命中一次。使用现有 TalentBuff 同源标记（GuardPolicy.markBuff，当前 30101）记录覆盖，并按 markIntervalMs 周期通过怪物原 TakeLead 跨过正常转火门槛，再加 markLeadAttack 倍攻击力的仇恨；合法战斗中刷新 markSeconds。不得将选中或未命中当作命中，也不得扩展到未参战路过怪。脱战、死亡、超距、武器切换等沿用原清理规则；不绕过强制目标或 Boss 规则。数据来自 propAI/propBuff 源 Excel，不能只改生成 bytes。实现与隔离测试见 migration/modules/tank-threat/README.md。

用存档副本重登，记录实际技能开始、Hit 帧和目标 HP。对比新刷怪、死亡移除、目标丢失和跨建筑追击。可参考 tools/facility-repair/MonsterResumeProbe.cs，其三怪断言只适用于对应样本。

按需查阅 [monster-ai](../../../examples/unitys/rpg3x/migration/modules/monster-ai/README.md)、[auto-combat](../../../examples/unitys/rpg3x/migration/modules/auto-combat/README.md)、[chase-stability](../../../examples/unitys/rpg3x/migration/modules/chase-stability/README.md)、[death-navigation](../../../examples/unitys/rpg3x/migration/modules/death-navigation/README.md)。
