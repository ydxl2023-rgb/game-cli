# 本地 HTTP 登录协议（2026-12-04）

> 当前结构已按用户后续要求简化：使用 Rpc、统一 Protocols.cs 和 DataBaseService；本文记录此前阶段。见 [当前结构](../local-server-simplify/README.md)。

## 依据与流程

参考只读源码：G:/Oathxs/rts3x/developments/client/client/Assets/Scripts/System/LoginSystem.cs 与 Protocols/WebProtocols.cs。保留其 Host discovery → 登录地址选择 → Login → 写入玩家身份 → 成功事件的顺序。没有照搬以设备名作为密码、字符串分割地址或把 HostResponse 当 LoginResponse 的写法。

当前按钮流程：

1. LoginEntity.BeginHomeEntry 锁定按钮和所选区服，创建本地持久游客 accountId（GUID N，不读取设备硬件身份/设备名密码）。
2. XRpc.ReqHost(ReqHost,null) 使用原生成 HTTP 发送方法，绑定的本地 HTTP session 调用 LocalServer.ReqHost。
3. 服务检查 accountId、版本、区服状态，返回 local://server/<id> 和有效期120秒的一次性 ticket。失败不进入下一步。
4. LoginSystem.[RpcServerCallClient] ReqHost 校验响应 requestId/区服和 endpoint。local 继续使用已绑定本地 session；正式 HTTP(S) endpoint 使用 Uri 解析并重建原 HTTP 会话。
5. XRpc.ReqLogin(ReqLogin,null) 提交 ticket、账号、版本和区服。服务校验 ticket 绑定关系与期限，SQLite 创建或恢复唯一账号，成功后发放内存 sessionToken。
6. LoginSystem.[RpcServerCallClient] ReqLogin 验证并应用 pid/tmcreate/loginAt/sessionToken，然后发布 LoginSucceeded。MasterSystem 收到成功事件才加载 Home；按钮已不直接发布场景进入意图。
7. HomeWorld 的 ReqEnterHome 携带 pid/serverId/sessionToken，LocalServer 未登录或凭据不匹配明确返回 Unauthorized；成功后继续既有 Hero 与场景流程。

每个协议阶段有30秒 realtime超时。重复点击与选服由 enteringHome 锁阻止；失败恢复按钮并显示配置文本；旧 requestId、已关闭/停用页面的响应不会推进流程。HomeReady 后关闭登录页，保留当前会话给Home；重新打开登录页清除客户端会话并重新执行登录。

## 通信契约与修改边界

IRpcInterface 新增 [RpcClientCallServer(Http)] ReqHost(ReqHost,Action<int,HostResponse>) / ReqLogin(ReqLogin,Action<int,LoginResponse>)，请求命名遵循 Req 前缀，响应沿用参考 HostResponse/LoginResponse。

生成器源码和DLL未改：仍只生成发送方法。XNetRpc.CallHttpServer 原签名增加识别 Http 路由上的 XLocalSession；其 Post<T> 仅序列化/解码请求body，callback是本地HTTP控制流，不进入数据包。回应(code,T)隔离后按原方式分发 RpcServerCallClient 再交付可选callback，并finally回收。LoginSystem 使用注册接收方法推进状态，callback传null，避免两处重复推进。

LocalServer 将SQL工作放专属线程，将HTTP completion放主线程Update执行。会话关闭抑制迟到completion，重复completion只交付一次，未绑定/不支持会话明确失败。原网络HTTP失败仍由原ConnectFailure机制报告，产品的阶段超时确保不会永久锁住登录按钮。

未来替换正式服务时，装配原 HTTP bootstrap 会话和 TCP 游戏会话，保持上述业务流程与DTO契约。正式服务需实现本次的accountId/ticket/sessionToken字段与既有XHttpResponse<T>外层包装；本轮未联网，没有宣称兼容旧rts3x服务端的全部字段或完成在线认证。

## 持久化

数据库仍为 home.homeentity.hero.sqlite3，schema从1迁至2，新 local_account 保存唯一profile账号、pid=1、创建/登录时间与最近选择的区服。旧Hero表和数据不变，旧文件不删除。相同账号重启保持pid/创建时间/完整Hero；不同账号明确拒绝，避免把现有单Hero档案交给其他身份。

当前是单本地游客档案，不是多账号或多区服独立存档。区服选择经过配置校验并绑定本次token，但不会凭演示区服列表虚构多套玩家数据。token只在进程内保存，重新登录替换旧token，应用关闭后失效；不宣称它是正式账号密码认证。accountId存现有PlayerPrefs命名键，客户端不持久化token。

## UI 与配置

通过Unity CLI Excel修改 propCommonText.xlsx，e2cs正式导出新增 LOGIN_CONNECTING、LOGIN_AUTHENTICATING、LOGIN_AUTH_FAILED；同步CommonText与Language生成代码/运行数据。不新增原登录UI没有的按钮，不修改prefab。

## 验收

runs/20261204-local-login：

- acceptance：真实原生成器、RPC、本地HTTP session、SQLite、授权TCP Home；覆盖非法票据/版本/维护/账号、未登录及错误凭据、token轮换、稳定账号、schema1升级2、全部既有Hero图/精度/回滚回归。最终数量见results.txt。
- http-runtime-tests：27项，真实runtime，body-only序列化、callback主线程/关闭/重复/隔离、会话替换与失败路径。
- repository-tests：18项，真实SQLite账号持久化、不同账号拒绝、迁移失败回滚和旧Hero图保持。
- Unity：真实登录按钮；Host拒绝、不重复发送、超时解锁与迟到忽略；真实Host/Login后Home；加载取消、移动/动画/导航、退出重进。补充关闭Login页面和重启身份验证见unity-result.txt及unity-profile.json。

期望的拒绝与超时仅记录Warning；Console error应为0。临时Editor探针验收后移除，归档脚本不是产品功能。独立测试使用临时DB；真实Unity运行会正常创建本地账号、更新登录时间并保持原Hero。

平台边界仍为Windows x64 Mono SQL；产品既存Editor-only配置打包限制未在此切片解决，不宣称完整Player发布。
