---
name: rpg3x-sql
description: RPG3X 项目中维护 com.oathx.sql 的连接、参数绑定、同步事务、版本迁移和存档恢复。
---

# SQLite 存储库

以 `examples/unitys/rpg3x` 为产品根。先读 [工程约定](../../../examples/unitys/rpg3x/AGENTS.md)，涉及 C# 时遵守 [开发规范](../development-rules/SKILL.md)。旧 Lua 工程只读。历史记录与当前实现冲突时，按用户最新约定和实际源码核对。

## 定位

从 client/LocalPackages/com.oathx.sql 的 SqlDatabase.Open、ISqlDatabase 和 ISqlSession 核对当前签名。保持库独立于 Unity、Entity、RPC 和 JSON。

## 实施

单次读用参数化 Scalar 或 Query。多步写入共用事务，异常回滚。同步回调不代表异步。定点值以 Raw Int64 保存。迁移按版本顺序提交 DDL、数据与版本号，先核对旧库结构。

## 验收

用临时库验证重开、唯一约束失败回滚、迁移重跑、参数与 Blob 往返。用户要求重置时先确认范围和停止写入，用 SQLite backup 备份，再检查 integrity_check 与未涉及表。任务重置和世界重置分开。

按需查阅 [sql](../../../examples/unitys/rpg3x/migration/modules/sql/README.md)、[server-initialization](../../../examples/unitys/rpg3x/migration/modules/server-initialization/README.md)。
