---
name: rpg3x-maths
description: RPG3X 项目中维护 com.oathx.maths、f64、定点向量与帧同步数值转换。
---

# 定点数学库

以 `examples/unitys/rpg3x` 为产品根。先读 [工程约定](../../../examples/unitys/rpg3x/AGENTS.md)，涉及 C# 时遵守 [开发规范](../development-rules/SKILL.md)。旧 Lua 工程只读。历史记录与当前实现冲突时，按用户最新约定和实际源码核对。

## 定位

读取 client/LocalPackages/com.oathx.maths/Runtime/fp 与调用端 Oathx.Battle.Maths，核实 Raw、比例、舍入、乘除中间值和溢出约定。不要重新引入 Fix.cs。

## 实施

逻辑、行为树、表达式和寻路共享定点语义。配置装配阶段转换，内部使用 FromInt、Ratio 或 FromRaw。Unity 向量与浮点只在输入输出边界转换。SQL 用 Int64 保存 Raw。

## 验收

验证正负数、极小量、边界、向量归一化和存档往返。固定种子与输入，对比不同渲染帧率下同一逻辑帧的 Raw。

按需查阅 [battle-runtime](../../../examples/unitys/rpg3x/migration/modules/battle-runtime/README.md)、[damage](../../../examples/unitys/rpg3x/migration/modules/damage/README.md)。
