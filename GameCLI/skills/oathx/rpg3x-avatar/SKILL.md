---
name: rpg3x-avatar
description: RPG3X 项目中维护 ActorShape、角色外观、挂点、换装、动画控制器、动作循环及死亡表现。
---

# 角色装配与动画

以 `examples/unitys/rpg3x` 为产品根。先读 [工程约定](../../../examples/unitys/rpg3x/AGENTS.md)，涉及 C# 时遵守 [开发规范](../development-rules/SKILL.md)。旧 Lua 工程只读。历史记录与当前实现冲突时，按用户最新约定和实际源码核对。

## 定位

读取 [Avatar](../avatar/SKILL.md)、旧 XUnitShape 和当前 ActorShapeFactory。按角色表和控制器检查骨骼、挂点、局部变换与实际 Override Clip。保留原 Data 资源相对目录。

## 实施

在帧边界一起切换模型、控制器、逻辑时间线和相机跟随，保持位置、朝向与输入。预览不写正式装备。运行时克隆动画移除旧事件，按 executionId 管理结束，避免攻击后闪回默认姿势。

## 验收

检查 Idle、Fight、行走转弯、动作结束和死亡溶解。循环验证要观察首轮以后的骨骼变化。确认死亡立即解除导航占位，表现尾效可以继续。

按需查阅 [actor-appearance](../../../examples/unitys/rpg3x/migration/modules/actor-appearance/README.md)、[weapon-switch](../../../examples/unitys/rpg3x/migration/modules/weapon-switch/README.md)、[death-dissolve](../../../examples/unitys/rpg3x/migration/modules/death-dissolve/README.md)。
