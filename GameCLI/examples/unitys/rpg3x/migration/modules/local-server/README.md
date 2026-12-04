# 原 RPC 会话架构接入 LocalServer（2026-12-04）

> 当前结构已按用户后续要求简化：使用 Rpc、统一 Protocols.cs 和 DataBaseService；本文记录此前阶段。见 [当前结构](../local-server-simplify/README.md)。

## 当前规范

后续本地登录已接入 Host → Login → Home：接口增加 HTTP ReqHost/ReqLogin，ReqEnterHome 必须携带登录返回的 pid、serverId、sessionToken；数据库升级至 schema 2 保存游客身份。本文下面的单 EnterHome/schema 1 描述属于初始接入阶段，当前流程见 [本地登录](../local-login/README.md)。

依据 G:/Untiys/UnityRpcExample/Assets/MsgPackExample/MsgPackExample.cs 及该工程的 XRpcInject/XNetRpc：RpcClientCallServer 是发送协议，生成器或 IL 注入只补发送方法体；RpcServerCallClient 是客户端接收处理；Startup 注册协议与解析器，CreateServer/会话绑定选择传输，Update 分发响应，Shutdown 清理。

本轮已恢复 rpg3x WidgetGenerator.cs 为 development 原版本，源码 SHA256 完全相同（805E4FD1EFD92451BCEA4784A5FD57D31CA05BC835AE635F398F0DA3352B6D1C）。重新构建并部署 client/Assets/WidgetGenerator.dll，保留 meta。不再生成 Initialize、Shutdown、XRpcRemote 或 Local 反射调用。没有修改 development 或 UnityRpcExample。

## 产品调用

Systems/LocalServer/XRpc.cs 的 [RpcInterface] IRpcInterface 只声明：[RpcClientCallServer(XRpcType.Tcp)] void EnterHome(ReqEnterHome request)。原生成器输出 RpcInterface 实现与 Rpc 静态发送方法。产品 XRpc : Rpc 仅沿用用户要求的名称，继承静态发送入口，不持有服务器句柄、不管理生命周期、不手写重复发送方法。

```
XRpc.EnterHome(request)
  → 原生成 Rpc.EnterHome / RpcInterface.EnterHome
  → XNetRpc.CallTcpHash / CallHash
  → 当前 Tcp 路由绑定的 XNetSession
      本地：XLocalSession 解码 → [RpcOfflineCallLocal] LocalServer.EnterHome
      远程：原 Tcp session → Socket
  → LocalServer 工作线程执行 SQLite
  → LocalServer.Update 将响应通过原 CallLocal 放入接收队列
  → XNetRpc.Update 解码并分发
  → HomeWorld.[RpcServerCallClient] EnterHome(reply)
```

装配代码：

```csharp
XNetRpc.Startup(new object[] { new RpcInterface() });
XNetRpc.BindSession(XRpcType.Tcp, new XLocalSession(localServer));
```

这里 Tcp 是发送协议原定的逻辑通道，XLocalSession.Type 是 Local。运行时把该通道绑定到本地会话，无需为了切换运行模式改协议标签或生成代码。远程模式按原库配置创建 Tcp Socket 会话即可；当前没有配置真实服务器或宣称网络接入完成。

BindSession 替换路由会关闭旧 session；session 不拥有 LocalServer 的存储生命周期。已经接受的本地工作仍可能产生响应，业务用 requestId 过滤。实际应用关闭时先卸载世界、注销接收方法，排空本地存储工作并丢弃未投递响应，再 Shutdown RPC 清理会话/协议/队列。HomeWorld 在发送前注册，在关闭时注销；已接受一个回应后清除 requestId，忽略重复/其他世界的回应。

## 职责与修改范围

- 删除前两轮的 IGameServer/GameServer/XLocalRpc，以及全局 RegisterOffline/UnregisterOffline/CallOffline 实验接口。无业务接口句柄切换。
- LocalServer 是普通业务类，离线标记方法收到的是反序列化 DTO；内部数据库线程和队列仅用于避开主线程 SQL IO，没有另一套 RPC。
- XLocalSession 扫描所属服务器的 public 离线标记方法，在当前线程解码并分发，支持协议注册的自定义 hash。包交给 session 后由其负责回收。Close 释放 session 的处理表，不销毁业务服务器。
- 沿用原 CallLocal 的接收队列语义；按已注册协议 hash 构造回应，兼容自定义 hash，不将它变为服务请求入口。
- 原发送包固定4096字节且池重用分支遗漏return；本次真实大响应暴露了限制，已补写入扩容及池复用。接收与延迟接收明确包所有权，异常也回收；Shutdown 清理协议映射、等待及队列，支持同进程重启。
- 原 parser 保留 decimal JSON 精度，修复 primitive bool 拆箱。请求与响应均只传数据，不把 Action 委托放入 Socket 协议。

## 数据保持

数据库仍为 Application.persistentDataPath/home.homeentity.hero.sqlite3。七张关系表与 schema v1 不变，旧 home.heroentity.heroid/<heroId>.json/.bak 只在无 SQL Hero 时导入，原文件保留。Hero、装备 GUID、完整词条和 decimal 精度保持。

当前业务仅实现进入 Home 的创建/读取。成长、穿戴、结算应继续新增发送协议、LocalServer 处理方法及客户端响应方法。HomeEntity 只管理主线程客户端实体，不直接保存数据库或文件。

## 验收

证据 runs/20261204-rpc-session：

- generator-tests：11 项，实际恢复的 analyzer 生成并执行原发送代码、默认/显式 hash、元数据、XRpc 静态继承入口，确认没有新增生成生命周期。
- acceptance：38 项，实际生成器/真实RPC runtime/真实SQLite完整双向链路；序列化隔离、18KB响应、28位decimal、关系数据、导入/备份/失败回滚、请求关联、主线程Update、SQL锁下非阻塞、订阅注销、会话切换、关闭重启及自定义hash双向路由。网络替身仅记录数据包，不代表联网验证。
- runtime-tests：13 项，真实session/parser/packet源码，70KB包、池复用、bool/decimal、异常及关闭；仅Unity日志和未使用依赖有stub，完整XNetRpc另由acceptance覆盖。
- Unity 实际 Login/Home 加载取消、移动动画、导航、重复进入、退出重进通过；编译/Console与重启证据同目录。
- 产品代码零 error，架构零 issue；包内既有历史格式问题未进行无关批量整改。

SQL 平台仍限已验证 Windows x64 Mono。完整产品 Player 存在既有 Editor-only 配置加载限制；本轮不宣称 Player 发布或真实远端通信完成。

此前 runs/20261204-local-server 和 runs/20261204-xrpc 属于已替代方案证据，引用旧接口的测试不作为当前验收入口。

最终验收：停止重启后完整 Home 再次 PASS ALL，SQLite 和旧文件 SHA256 全部保持不变（profile-result.json）。移除临时 Editor 探针后编译完成，Console error 0；产品代码检查 error 0、review 6（既存预处理/null边界），架构 error 0。
