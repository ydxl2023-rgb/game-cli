---
name: rpg3x-entities
description: RPG3X 项目中实现 MasterEntity、HeroEntity、ItemEntity、技能天赋、装备和战斗 Actor 转换。
---

# 战斗外实体

以 `examples/unitys/rpg3x` 为产品根。先读 [工程约定](../../../examples/unitys/rpg3x/AGENTS.md)，涉及 C# 时遵守 [开发规范](../development-rules/SKILL.md)。旧 Lua 工程只读。历史记录与当前实现冲突时，按用户最新约定和实际源码核对。

## 定位

先读 [Entity 规范](../entity/SKILL.md)，沿 LocalServer 登录全量数据到 MasterSystem 查询。区别英雄实例 ID、配置 ID 与战斗 actorId。

## 实施

MasterEntity 汇总英雄集合、主角、章节与任务，MasterSystem 接管英雄业务。UnitEntity 初始化共享属性。装备、技能、天赋用类型化实体或加密属性，避免 JObject。进世界时复制属性和技能给工厂创建的 Actor，不共享可变集合。

## 验收

验证多名同模板英雄、装备加成只应用一次、切换主角、重登还原和战斗退出后临时 BUFF 不回写。

按需查阅 [master-entity](../../../examples/unitys/rpg3x/migration/modules/master-entity/README.md)、[hero-entity](../../../examples/unitys/rpg3x/migration/modules/hero-entity/README.md)、[hero-items](../../../examples/unitys/rpg3x/migration/modules/hero-items/README.md)、[unit-entity](../../../examples/unitys/rpg3x/migration/modules/unit-entity/README.md)。
