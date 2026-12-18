---
name: rpg3x-facilities
description: RPG3X 项目中接入可攻击建筑、NPC 站位、修复模型、交互按钮和解锁表现。
---

# 建筑交互与修复

以 `examples/unitys/rpg3x` 为产品根。先读 [工程约定](../../../examples/unitys/rpg3x/AGENTS.md)，涉及 C# 时遵守 [开发规范](../development-rules/SKILL.md)。旧 Lua 工程只读。历史记录与当前实现冲突时，按用户最新约定和实际源码核对。

## 定位

核对 propBuilding 与 propFacility 的 ID、实例、受击区域和模型。区分可攻击、可交互、已解锁。用 Rpg3x > Home > NPC 站位编辑器，保留已有 NpcAnchor。

## 实施

手调位置和 Y 轴朝向，同步配置并核对可达性。进入半径弹按钮，结算后施工、原位换模、单段出现特效与 NPC，绿色头顶名取配置。触发点、受击边界和模型中心分别计算。

## 验收

检查门口可见性、离开隐藏、重复点击、受损、暂停和施工中退出重进。重登还原已提交版本，避免重复扣费或 NPC。

按需查阅 [npc-anchor](../../../examples/unitys/rpg3x/migration/modules/npc-anchor/README.md)、[facility-repair](../../../examples/unitys/rpg3x/migration/modules/facility-repair/README.md)、[extra-facilities](../../../examples/unitys/rpg3x/migration/modules/extra-facilities/README.md)、[buildings](../../../examples/unitys/rpg3x/migration/modules/buildings/README.md)。
