---
name: rpg3x-battle
description: RPG3X 项目中维护 Oathx.Battle、IActor、工厂、属性修饰、技能和 BUFF 数据及固定帧更新。
---

# Battle 角色与属性

以 `examples/unitys/rpg3x` 为产品根。先读 [工程约定](../../../examples/unitys/rpg3x/AGENTS.md)，涉及 C# 时遵守 [开发规范](../development-rules/SKILL.md)。旧 Lua 工程只读。历史记录与当前实现冲突时，按用户最新约定和实际源码核对。

## 定位

入口为 client/Assets/Scripts/Systems/Fight/Battle。核对 IActor、XActor、ActorUtility、VirtualWorld 与 MasterActorFactory。纯逻辑程序集不依赖 MonoBehaviour、Unity 或生成表。

## 实施

世界注册工厂、添加销毁查找角色、重建 friends/enemies 并统一推进 Update(f64)。Actor 保存属性、技能、BUFF、输入与执行数据。沿用单个 ActorUtility 的静态操作，不再引入 Set 容器或工具类 Tick。属性支持动态添加、复制、应用及基础值、加法、乘法、最终值，Set 直接设置基础值。

## 验收

覆盖修饰叠加与按来源撤销、复制隔离、重复注册、死亡销毁与敌友更新。相同输入步序和随机种子比对逐帧结果。

按需查阅 [actor-structure](../../../examples/unitys/rpg3x/migration/modules/actor-structure/README.md)、[battle-runtime](../../../examples/unitys/rpg3x/migration/modules/battle-runtime/README.md)、[logic-world-merge](../../../examples/unitys/rpg3x/migration/modules/logic-world-merge/README.md)。
