---
name: rpg3x-scene
description: RPG3X 项目中维护 Home 地形、道路、场景分组、材质合并和静态阴影。
---

# Home 场景与地形

以 `examples/unitys/rpg3x` 为产品根。先读 [工程约定](../../../examples/unitys/rpg3x/AGENTS.md)，涉及 C# 时遵守 [开发规范](../development-rules/SKILL.md)。旧 Lua 工程只读。历史记录与当前实现冲突时，按用户最新约定和实际源码核对。

## 定位

先读 Home 场景构建器、TerrainData、Buildings 与装饰节点。以当前场景实例和用户手调坐标为准。记录修改前渲染批次、材质与导航覆盖。

## 实施

可交互建筑进 Buildings，装饰按类型归组。平地用低细节纯色草地与浅泥路，营火附近保留对比。按兼容着色参数合并材质，保留单体受损、修复切换与锚点。静物固定烘焙，角色用脚底圆形阴影。

## 验收

检查昼夜、相机移动、近远景和遮挡。改变地表或障碍后复烘导航，材质优化对比相同视角下批次与帧耗。

按需查阅 [home-terrain](../../../examples/unitys/rpg3x/migration/modules/home-terrain/README.md)、[home-hierarchy](../../../examples/unitys/rpg3x/migration/modules/home-hierarchy/README.md)、[home-materials](../../../examples/unitys/rpg3x/migration/modules/home-materials/README.md)、[home-ground](../../../examples/unitys/rpg3x/migration/modules/home-ground/README.md)、[foot-shadow](../../../examples/unitys/rpg3x/migration/modules/foot-shadow/README.md)。
