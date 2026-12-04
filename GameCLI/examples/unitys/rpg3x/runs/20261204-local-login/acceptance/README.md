# 本地 Host → Login → Home 独立验收

2026-12-04：66/66 通过，原始输出见 results.txt。从本目录执行 `dotnet run --project Acceptance.csproj`。

使用实际部署 WidgetGenerator.dll analyzer、IRpcInterface/XRpc、LocalServer、LocalAccountRepository、LocalHeroRepository、Hero/HomeEntity、RPC runtime、实际 SQLite 原生库与当前 LoginServer/英雄配置 JSON。

Host/Login 路径：生成 XRpc.ReqHost/ReqLogin → 原 CallHttpServer → HTTP 路由的 XLocalSession → 请求包序列化/解包 → LocalServer worker → SQL → LocalServer.Update → 响应包往返 → owner 线程 HTTP callback。Home 路径：生成 XRpc.EnterHome → Tcp 路由 XLocalSession → worker → CallLocal → XNetRpc.Update → 已注册客户端处理函数。所有回复检查调用线程和 requestId，HTTP 回调不写入数据包。

新增业务检查：未登录拒绝 Home；无 Host/坏 ticket；版本不匹配；维护和未知区服；非法账号格式；票据绑定账号及一次性使用；票据过期拒绝且数据库全部账户字段/当前登录不变；合法 Host 返回 local 端点；Login 返回稳定 pid、创建时间及会话；错误 token/pid/server；重复登录轮换 token、旧 token 失效；数据库拒绝其他账号；失败后正常重试；关闭重开稳定身份；schema 1 → 2 升级保留完整 Hero 图；账户表唯一 profile。

保留原 session 38 项回归：GUID、SQLite 权威/回滚/旧存档与备份导入、完整装备/技能/天赋数据、28 位 decimal、18KB 扩展数据、请求响应隔离、owner 收包、监听注销、session 切换/自定义 hash、SQL 锁下非阻塞、100 个请求、HomeEntity 原子 Apply。Fixture 通过真实 Host/Login 获得权限，不直接注入服务端认证状态。每轮使用独立临时数据库并清理，不访问真实玩家存档。

边界：Unity Debug/Time、XEntity 生命周期、InitializeAttribute 和配置加载入口为测试宿主替身；未运行的 TCP/Web/HTTP 网络 factory/HTTP session 与 XNetCallMethod 类型用拒绝执行的替身。记录型 socket 只验证路由，无真实网络请求。双击/关闭 HTTP callback 由 runtime Agent 的专项测试覆盖；本验收不代表 Unity UI 或真实远端服务通过。过期用例在 Host 回包、worker 无待执行请求时，仅在测试宿主反射将对应 HostGrant.expiresAt 设为过去，再经实际 ReqLogin 验证 Unauthorized；未等待 120 秒，未改生产时间逻辑。

