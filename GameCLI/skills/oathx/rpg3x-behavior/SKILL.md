---
name: rpg3x-behavior
description: RPG3X 项目中开发 com.oathx.behavior 的单体树、群体树、可视化节点和表达式绑定。
---

# 行为树库与编辑器

以 `examples/unitys/rpg3x` 为产品根。先读 [工程约定](../../../examples/unitys/rpg3x/AGENTS.md)，涉及 C# 时遵守 [开发规范](../development-rules/SKILL.md)。旧 Lua 工程只读。历史记录与当前实现冲突时，按用户最新约定和实际源码核对。

## 定位

从 BehaviorContracts、BehaviorService、BehaviorTree、BehaviorExpression 和包内 Editor 入手。以 AI 可构造的稳定节点 ID、参数和连接为基础，拖动布局不改变执行次序。

## 实施

共用树定义时隔离每个执行实例的状态和黑板。时间用 f64。通过注册查询和命令连接宿主。BehaviorAIAgent 禁用时 Stop，终态下一帧 Reset，错误状态保留诊断。

## 验收

验证单体与群体并行运行互不污染、Running 恢复、切换输入中断、非法连接、保存重开和表达式错误定位。

按需查阅 [monster-ai](../../../examples/unitys/rpg3x/migration/modules/monster-ai/README.md)。
