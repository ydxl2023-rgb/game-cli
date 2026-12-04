# com.oathx.sql（2026-12-04）

## 本轮范围

新增独立UPM包 client/LocalPackages/com.oathx.sql，命名空间Oathx.Sql，纯C# Runtime程序集无UnityEngine、Entity、Battle、JSON或RPC依赖。manifest已接入。此轮仅交付存储基础，不实现LocalServer/RPC业务，也不删除或转换当前HeroStore文件存档。

接口：ISqlSession.Execute/Query/Scalar，ISqlDatabase.Transaction/Migrate/schemaVersion/Dispose；入口SqlDatabase.Open，结果SqlRow。参数使用SQLite prepared statements，结果完全物化，Blob读取返回副本。拒绝隐式decimal→double、对象JSON化、多个语句和事务控制绕过；定点数可存原始Int64。

事务锁覆盖同步回调，成功COMMIT，失败ROLLBACK。SQLite自动回滚后禁止继续访问造成意外autocommit。迁移DDL/data与user_version一起提交，版本从1连续推进，已完成版本跳过。需要应用层自行拒绝超出其支持范围的新schema版本。

## 原生部署

官方SQLite 3.54.1 Windows x64 DLL，下载archive SHA3与官方值一致，DLL本身SHA256见包内native-provenance.json。通过Unity PluginImporter配置Windows Editor/x64 Mono Player，不手写meta。独立Editor构建检查明确拒绝当前未携带原生二进制或未验证AOT回调的其他平台/IL2CPP，不能将纯C#编译通过当成跨平台部署完成。

## 使用边界

LocalServer后续持有连接并在工作线程执行SQL，回主线程再更新Entity；当前库没有隐藏的线程调度或Unity回调。同步Transaction禁止async lambda或等待另一个需要同连接的任务。数据库不向客户端暴露通用SQL，业务请求、校验、幂等ID、账号隔离和表结构由后续LocalServer实现。

## 验证

独立真实SQLite验收36项通过：中文/emoji/NUL文本、SQL注入参数、Blob/NULL、Int64精度、失败事务、引擎自动rollback、迁移回滚与版本、外键、跨线程隔离、文件重开、释放句柄。包内Tests~可独立执行，使用临时数据库而非玩家存档。

Unity Editor工作线程测试已通过：实际插件加载、事务回滚、迁移、Unicode、Int64和关闭重开。代码检查零error，三个null边界review人工确认是明确的输入契约；架构零issue。完整证据见runs/20261204-sql。Player验收结果单独记录，不推断未测试平台。

Windows x64 Mono standalone validation: build succeeded with zero errors; player exit code 0; actual SQLite 3.54.1 worker-thread CRUD, rollback, migration, Unicode/Int64 and file reopen all passed. Evidence: runs/20261204-sql/build-result.txt and player.log.
