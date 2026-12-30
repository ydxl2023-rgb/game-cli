---
name: rpg3x-pathfinder
description: RPG3X 项目中维护 com.oathx.pathfinder 统一接口、分区寻路、动态避障、平滑与编队轮廓。
---

# 定点 A* 运行时

以 `examples/unitys/rpg3x` 为产品根。先读 [工程约定](../../../examples/unitys/rpg3x/AGENTS.md)，涉及 C# 时遵守 [开发规范](../development-rules/SKILL.md)。旧 Lua 工程只读。历史记录与当前实现冲突时，按用户最新约定和实际源码核对。

## 定位

对外查 client/LocalPackages/com.oathx.pathfinder/Runtime/PathfinderService.cs。调用 FindPath、TryFindPath、AddAgent 等现有重载，Unity 坐标在边界转换。编队用 FormationContour 和 FormationNode，检查轮廓采样顺序与落格。

## 实施

Home 当前为 192×192、每格 1 单位，分区大小 32。HomeTerrain 原点为 (-126, 0, -90)，网格与地形的 XZ 范围一致。工具从地图读取原点、宽度和格长，使用 TryWorldToCell 换算。裁切后按世界坐标核对保留区域的通行与高度，并验证村外刷怪点可进镇。保留标准 A* 回退、对角防穿角、动态版本重算和 GridCrowd 局部避让。空旷区域直达，wallPenalty 当前取 0，弧线实验已撤回。摇杆走 MoveAgent，死亡立即移除占位。

Home 单目标入侵使用 PathfinderService.PrepareFlowField、TryFollowFlow 和 IsFollowingFlow。每个寻路服务维护一张局部多源流场，围绕水井的静态攻击位作为终点。动态阻挡变更后按逻辑步重建，旧方向必须再验证才能继续。排队优先选择下坡空位，局部堵塞保留限额绕行。独立目标和巡逻保留 A*，手动方向输入直接移动。

## 验收

比较短途、跨区、不可达、封门重算、密集群体和编队点位。记录成功率、路径长度、扩展数、平均与 P95、GC，区分 Editor 与真机。

按需查阅 [partitioned-navigation](../../../examples/unitys/rpg3x/migration/modules/partitioned-navigation/README.md)、[death-navigation](../../../examples/unitys/rpg3x/migration/modules/death-navigation/README.md)、[path-curve](../../../examples/unitys/rpg3x/migration/modules/path-curve)。
