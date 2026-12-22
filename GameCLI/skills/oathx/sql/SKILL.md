---
name: oathx-sql
description: 复用 com.oathx.sql 本地 SQLite 独立包时核对接口、原生依赖、事务、迁移与测试。
---

# Oathx SQL

先读并遵守[开发规范](../development-rules/SKILL.md)。按目标项目的 LocalPackages 独立快照核实签名、后端与构建检查器。产品表、账号、恢复与线程调度由各项目维护。RPG3X 的服务器示例见[专项](../rpg3x-sql/SKILL.md)。

- 复用 SqlDatabase.Open、ISqlDatabase 与 ISqlSession。每个库明确连接所有者及释放点。参数化单语句 Execute、Query、Scalar，同步 Transaction 回调禁止 async、嵌套事务或等待同一连接上的异线程工作。回调异常须传出。提交成功后才能发布可变状态与事件。
- Migrate 依次提交新版本和数据。先拒绝未来版本，保留已存在库及旧档。事务与存档导入在隔离副本重放，验证失败回滚、重复启动及恢复。在线备份使用 SQLite backup。定点原值与时间按 Int64 参数传入。
- 核对目标包 native-provenance.json、许可和哈希。0.1 仅支持 Windows x64 Editor 和 Mono Player。包含 Native~/build.py 的 0.2 快照新增 Android ARMv7、ARM64 IL2CPP。复验静态 AOT 回调、ABI、导出、库依赖和构建产物，禁止移除预检。程序集、原生库、安装包、真机分别验收。
- 参考[独立包说明](../../../examples/unitys/miniwow/client/LocalPackages/com.oathx.sql/README.md)。运行 Tests~/Acceptance.csproj，检查延迟外键提交失败、锁冲突和重开。SqlDatabase.queryCount 统计成功 Query 与 Scalar，含元数据。writeCount 统计成功的业务 Execute，包含随后回滚的语句。commitTicks 按 Stopwatch.Frequency 换算成功 COMMIT 耗时。由连接所有者在同步操作前后取差。
