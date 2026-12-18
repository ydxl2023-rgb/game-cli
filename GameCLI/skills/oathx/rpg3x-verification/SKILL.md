---
name: rpg3x-verification
description: RPG3X 项目中操作 UnityCLI 编译、控制台、Play Mode、隔离存档回归与项目验收。
---

# Unity 运行验收

以 `examples/unitys/rpg3x` 为产品根。先读 [工程约定](../../../examples/unitys/rpg3x/AGENTS.md)，涉及 C# 时遵守 [开发规范](../development-rules/SKILL.md)。旧 Lua 工程只读。历史记录与当前实现冲突时，按用户最新约定和实际源码核对。

## 定位

确认项目身份、场景与 Play 状态。产品根运行 `client/Library/UnityCLI/UnityCLI.exe --project "$PWD/client" --format json run status`。同一编辑器串行操作。按功能选 tools 下探针，先核对前提和写入目录。

## 实施

compile --wait 后再查 console --type error --count 5。隔离 SQL 测试在登录前绑定测试会话，验证输入、逻辑、画面和持久化。测试旧档用 SQLite 一致副本。

## 验收

保存日志到 runs，通过 AssetDatabase 移除临时探针及 meta，复编并恢复现场。分开说明自测、独立验收、Editor、Player 和性能覆盖。

按需查阅 [home-entry](../../../examples/unitys/rpg3x/migration/modules/home-entry/README.md)、[monster-ai](../../../examples/unitys/rpg3x/migration/modules/monster-ai/README.md)、[hailstorm](../../../examples/unitys/rpg3x/migration/modules/hailstorm/README.md)。
