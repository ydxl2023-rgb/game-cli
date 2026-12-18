---
name: rpg3x-vfx
description: RPG3X 项目中制作 RPG3X 粒子、命中特效、弹道表现、传送、烟火、冰雨与昼夜灯光。
---

# 三维特效与光照

以 `examples/unitys/rpg3x` 为产品根。先读 [工程约定](../../../examples/unitys/rpg3x/AGENTS.md)，涉及 C# 时遵守 [开发规范](../development-rules/SKILL.md)。旧 Lua 工程只读。历史记录与当前实现冲突时，按用户最新约定和实际源码核对。

## 定位

先确认逻辑触发帧与表现挂点、旋转轴、粒子模拟空间。参考二维效果时重建真实三维体积，区分角色跟随、固定世界落点和命中时位置。

## 实施

表现由逻辑命令启动，按执行实例清理。移动中断停止发射，暂停冻结，卸载回收。入场用单段闪现，出生时序与业务分离。营火与炉火分别调范围，检查夜间光斑、材质高光和阴影开销。

村庄中交付物品、金币、木材、钻石均沿用收信的 HomeDisplayWorld.FlyItem 弧线、节奏与对象复用。按实际交付双方取起终点，在服务器确认后播放。新增物品补齐对应图标。

## 验收

从实际相机检查多个方位、昼夜与重叠施放，测粒子峰值、透明覆盖和灯光耗时。确保无重复打击、残留对象或表现驱动奖励。

按需查阅 [hit-effects](../../../examples/unitys/rpg3x/migration/modules/hit-effects/README.md)、[projectiles](../../../examples/unitys/rpg3x/migration/modules/projectiles/README.md)、[hailstorm](../../../examples/unitys/rpg3x/migration/modules/hailstorm/README.md)、[foot-shadow](../../../examples/unitys/rpg3x/migration/modules/foot-shadow/README.md)。
