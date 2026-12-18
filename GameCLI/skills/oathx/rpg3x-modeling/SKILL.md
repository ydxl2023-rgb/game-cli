---
name: rpg3x-modeling
description: RPG3X 项目中从参考图、废墟或旧导航重建低模建筑，制作修复变体并导入 Unity。
---

# Blender 建模与 FBX

以 `examples/unitys/rpg3x` 为产品根。先读 [工程约定](../../../examples/unitys/rpg3x/AGENTS.md)，涉及 C# 时遵守 [开发规范](../development-rules/SKILL.md)。旧 Lua 工程只读。历史记录与当前实现冲突时，按用户最新约定和实际源码核对。

## 定位

读取 art/repaired-buildings 和 tools/repaired-buildings 中对应的 build_*.py 与 *Import.cs。先确认所选建筑实例、朝向、地面基准、占地和挂点，记录正交相机下的轮廓。使用 Blender MCP 时先确认本机会话与当前文件，另存工作副本。

## 实施

以原导航占地、原挂点和原视角可见尺寸约束真实体积，允许补进深。保留屋顶、门洞和轮廓，侧后面也要有几何。修复版与废墟并存，共用枢轴，保留手调 NpcAnchor。按建筑拆分 FBX 到 client/Assets/Models，保留 .blend 和生成脚本。

## 验收

导入核对轴向、单位、法线、材质槽、包围盒和原位切换。对比正面、背面与游戏相机，确认无悬浮、穿插或 NPC 遮挡。

按需查阅 [repaired-buildings](../../../examples/unitys/rpg3x/migration/modules/repaired-buildings/README.md)。
