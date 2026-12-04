# 同步事务结果简化

ISqlDatabase/SqlDatabase 新增 Transaction<T>(Func<ISqlSession,T>)，Action 重载复用同一个事务执行实现。返回值只在 COMMIT 成功后交付，异常沿用回滚和连接锁保护。

DataBaseService.EnterHome 直接 return database.Transaction(Read)，去掉 COUNT 和闭包外 result；Read 单次查询主记录并在缺失时报原明确错误，角色及子表仍在同一事务内读取。Login 与 Migrate 同样直接返回事务结果。

SQL 实际 SQLite 测试42项通过，包含类型化结果/null、提交失败不返回结果、回滚后可复用，以及旧版全部36项回归。业务19项通过，包含登录初始化、持久化、升级和精确导入。运行分别在 sql/business 目录 dotnet run --project Acceptance.csproj。检查覆盖产品手写代码及 SQL Runtime；Unity 编译和 Console 检查另行记录。未重复场景表现回归。
