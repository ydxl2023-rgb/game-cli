# 统一 XRpc 独立验收

2026-12-04：38/38 通过。原始输出见 results.txt；从本目录执行 `dotnet run --project Acceptance.csproj`。

测试直接将生产 `client/Assets/WidgetGenerator.dll` 作为 Roslyn analyzer，输入真实 `Systems/LocalServer/XRpc.cs`，编译实际生成的 XRpc/XRpcRemote、LocalServer、LocalHeroRepository、Hero/HomeEntity、SQL、RPC 协议特性源码，使用当前真实配置 JSON 和包内 sqlite3.dll。未手写或替换统一 XRpc 门面。

保留原 LocalServer 26 项业务数据测试，额外覆盖主线程 Update 驱动回调、请求复制、真实 SQLite 写锁下提交不阻塞、回调状态码与业务 error 一致、调用方 requestId 保留、关闭排空、未初始化/Shutdown 明确失败、切换本地与远端句柄、切换时已提交请求仍完成以及旧 owner 不被隐式 Dispose。每个回调都核对提交线程 ID。SQLite 测试文件均为新建 GUID 临时目录，结束清理。

运行替身仅负责：Unity Debug、XEntity 生命周期与 InitializeAttribute、真实配置的文件加载入口，以及未使用的 XNetPacket 类型声明。远端测试以 XNetRpc.CallHttpServer 记录方法、参数和回调转发，因此只验收生成器转发契约，不代表 HTTP 网络或服务器接入通过。未操作 Unity；HomeWorld 场景取消、真实游戏主线程和 UI 由主任务另行验证。
