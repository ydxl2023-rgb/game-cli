---
name: rpg3x-grid-bake
description: RPG3X 项目中维护 Grid 烘焙、地形对齐、坡度、障碍层、预览及自动保存。
---

# 导航烘焙编辑器

以 `examples/unitys/rpg3x` 为产品根。先读 [工程约定](../../../examples/unitys/rpg3x/AGENTS.md)，涉及 C# 时遵守 [开发规范](../development-rules/SKILL.md)。旧 Lua 工程只读。历史记录与当前实现冲突时，按用户最新约定和实际源码核对。

## 定位

从 com.oathx.pathfinder/Editor 和 HomeTerrainSetup 核对 Terrain 世界原点、size、格宽和中心偏移。全图检查首末格、四角与坡地，绘制边角应采样实际地面。

## 实施

普通物体按世界 AABB 和当地地面高度判断。Minimum Obstacle Height 是障碍高度，Maximum Step 是地面高差。Ignore Obstacle Layers 优先，门洞用 Precise Obstacle Layers 和真实 Collider，检查复合子节点。Bake 成功自动保存，Save 用于另存。

## 验收

验证无碰撞木板、等阈值、门柱与门洞、树冠净空、取消烘焙和重开资产。大地图限制可见细格绘制。Scene 调试与 Game 的网格、路线开关分离。

按需查阅 [obstacle-bounds](../../../examples/unitys/rpg3x/migration/modules/obstacle-bounds/README.md)、[partitioned-navigation](../../../examples/unitys/rpg3x/migration/modules/partitioned-navigation/README.md)。
