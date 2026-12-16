---
name: rpg3x-expression
description: RPG3X 项目中开发 com.oathx.expression 的公式、注册方法、配置命令和行为树条件。
---

# 表达式计算库

以 `examples/unitys/rpg3x` 为产品根。先读 [工程约定](../../../examples/unitys/rpg3x/AGENTS.md)，涉及 C# 时遵守 [开发规范](../development-rules/SKILL.md)。旧 Lua 工程只读。历史记录与当前实现冲突时，按用户最新约定和实际源码核对。

## 定位

核对 IExpressionEngine 和 ExpressionEngine。先整理变量、参数类型、返回值、作用域和是否有副作用。对照 WorldEventUtility 的注册方式。

## 实施

Evaluate 只允许 Query，Execute 才运行 Command。配置加载时按签名编译，区分世界与角色上下文。ExpressionArguments 是临时视图，不缓存。定点运算共享数学库，禁止任意反射执行配置。

## 验收

覆盖未知函数、参数不匹配、条件误调命令、边界数值、重复求值与上下文隔离。错误定位到表、行 ID 和表达式。

按需查阅 [battle-effects](../../../examples/unitys/rpg3x/migration/modules/battle-effects/README.md)、[world-events](../../../examples/unitys/rpg3x/migration/modules/world-events/README.md)。
