# 原生 RPC Session 独立验收

2026-12-04：38/38 通过，原始输出见 results.txt。从本目录运行 `dotnet run --project Acceptance.csproj`。

验收编译实际部署的 WidgetGenerator.dll analyzer、实际 IRpcInterface/XRpc 协议和 LocalServer/Hero/HomeEntity/LocalHeroRepository，实际 XNetRpc、XLocalSession、XNetSession、XNetPacket、XNetInternalParser、XNetUtility/XNetMessageQueue 与 SQL 源码，并加载真实配置 JSON、LitJson.dll 和 sqlite3.dll。

完整路径：XRpc.EnterHome → 原生成 Rpc/RpcInterface → XNetRpc.CallTcpHash → 请求包序列化 → XLocalSession 解包调用 LocalServer → worker 写读 SQLite → LocalServer.Update 调用 CallLocal → 响应包序列化 → XNetRpc.Update → RpcServerCallClient 接收函数。测试没有替换这条路径的任何实现。

覆盖首次建库、GUID 重入/重启稳定、12 和 100 请求关联与隔离、旧 primary/bak 导入及原文件不修改、SQL 权威、损坏导入事务回滚重试、完整关系图、未知属性 ID、28 位 decimal、18KB 扩展字段、HomeEntity 原子 Apply/引用保持/过期 revision，以及请求提交非阻塞、owner 线程收包、监听注册注销、session 替换与在途请求、重复启动关闭、显式协议 hash 双向路由。每个返回消息检查 requestId 和接收线程。Dispose 按应用关闭契约丢弃尚未投递响应，测试不再要求关闭时完成请求回调。

测试替身边界：Unity 日志/Time、XEntity 生命周期、InitializeAttribute 和配置加载入口；未执行的 TCP/Web/HTTP factory 与 XNetCallMethod 类型。替换 socket 的 RecordingSession 仅记录真实序列化请求包，验证原 RPC 入口的路由切换，不代表真实网络收发或远程服务验收。未调用 Unity，场景 UI 及实际 Home 生命周期由主任务另验。

所有 SQLite/旧存档测试使用新建 GUID 临时目录并在测试结束清理，不访问实际玩家存档。

