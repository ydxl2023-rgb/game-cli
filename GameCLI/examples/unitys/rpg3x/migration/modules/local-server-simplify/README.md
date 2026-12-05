# 本地服务器结构简化（2026-12-04）

按本次用户要求替代此前 XRpc 别名、两个 Repository 及 LocalServer 专属线程/完成队列。

## 当前代码

- `client/Assets/Scripts/Systems/Protocols/Protocols.cs`：IRpcInterface、请求/响应 DTO、ServerError、ServerHeroData，以及 partial Rpc.Post。用户新增的空文件原名 Procotols.cs，按明确要求修正为 Protocols.cs。
- `Systems/LocalServer/LocalServer.cs`：生命周期、Host/Login/EnterHome 协议及其校验；不建表、不操作 SQL、不维护 worker 或完成队列。
- `Systems/LocalServer/DataBaseService.cs`：唯一数据库服务，直接创建连接、执行版本迁移、处理 Login 与 EnterHome 的关系表读写。连接首次访问时打开，初始化失败清理后允许重试，Dispose 关闭。
- `GamePlugin.cs`：创建并持有数据库服务和 LocalServer，装配原 RpcInterface 与本地会话，关闭系统后释放协议、RPC 与数据库。

删除 XRpc、LocalHeroRepository、LocalAccountRepository。没有用新类名包装旧 Repository。当前没有已实现的成长/换装写命令，因此没有凭空增加 Save API。

## 通信

客户端 `Rpc.ReqHost(request, null)` → 本地会话解码 → `LocalServer.ReqHost(request)` → `Rpc.Post(Http, nameof(ReqHost), code, response)` → 原 `XNetRpc.Update` → LoginSystem 的 RpcServerCallClient 接收方法。Login 与 TCP EnterHome 同理。

Rpc.Post 只是 partial Rpc 中调用原 XNetRpc.CallLocal 的投递入口；不手写发送协议，不改变 WidgetGenerator。生成器源码 SHA256 仍为 `805E4FD1EFD92451BCEA4784A5FD57D31CA05BC835AE635F398F0DA3352B6D1C`。

单参数本地 HTTP 处理器使用协议接收方法，调用端 complete 必须为 null；非 null 在执行前明确失败，不能无声丢回调。原双参数本地处理器与远程 HTTP 回调分支保持兼容。在线请求仍只序列化 body，不传 Action。

## 数据与执行边界

沿用原数据库路径和 schema 2，不重建或清空存档；保留 schema 1→2 升级、完整 Hero/装备/技能/天赋/精确属性、旧文件首次导入与事务回滚。账号仍为单本地游客档案，sessionToken 和短期票据仍只存于 LocalServer 内存。

当前数据库操作在调用线程同步完成；客户端结果仍由 RPC Update 延后分发。这样消除了 LocalServer 的独立调度层，但不代表 SQL 为异步或已验证大批量数据的帧耗时；未来大规模查询应先测量，再决定是否在存储服务内调度。

参考沿用：development WidgetGenerator 的发送生成、目标 XNetRpc.CallLocal 的序列化接收队列、现有 SqlDatabase 的参数化事务与迁移。产品差异来自本次明确要求：统一协议文件、直接 Rpc、单 DataBaseService；没有修改 development 或旧工程。

## 验证

证据位于 `runs/20261204-local-server-simplify/`：

- `http-runtime-tests/results.txt`：33 项实际 RPC runtime 断言，覆盖单参数直接回复、延后分发、数据隔离、显式回调拒绝、关闭队列，以及原回调/远程适配回归。
- `acceptance/`：真实生成入口、RPC、SQLite 的业务验收，具体数量和结果以 results.txt 为准。
- `unity-result.txt`：真实登录按钮，失败/重复点击/超时/关闭页面；直接回复在 Update 前不会到达；Host→Login→Home、加载取消、移动/动画/导航、退出重进全部通过。与重构前 unity-profile 快照比较，玩家身份与完整 Hero 一致。
- `code.json`、`architecture.json`：产品手写代码检查均无 error。临时 Editor 探针已移出 Assets，脚本归档于本目录。

真实远端未接入。本次没有扩大到 Player 配置打包与其他 SQL 平台支持。
