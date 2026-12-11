# 登录角色数据初始化

状态：self-tested。

用户确认：Entity是战斗外内存实体；LocalServer通过SQL读取完整角色信息，登录成功后立即下发并初始化客户端角色。参考现有LoginSystem.Host/Login、XLocalSession.Post、XNetRpc.CallLocal与DataBaseService.Transaction<T>，保留原发送生成器、协议注册和主线程回复分发，没有新建通信框架。

流程：Host → Login → SQL登录事务（缺失时创建默认角色，读取角色/装备/属性/插槽/技能/天赋）→ LoginResponse.data → LoginSystem验证并应用HomeEntity → HeroEntity及子实体 → LoginSucceeded → HomeWorld。

数据契约集中Assets/Scripts/Systems/Protocols/Protocols.cs。ItemData是传输快照，ItemEntity是独立内存实体。Restore和Capture复制嵌套数据，服务端不创建客户端Entity，Entity不访问数据库。配置字段原有JSON解析及RPC内部序列化继续使用原框架；业务图不再持有JObject。

删除ItemSchema与未使用的HeroStore文件存档/ImportLegacy入口；原SQLite表、GUID、已有扩展数据保持可读。Home取角色的EnterHome协议已删除。SetEquipment表示接受并安装快照，不再为了判断无变化而构造JSON。GetConfiguration返回共享只读约定的配置，调用方不得修改列表。

验证及复现：../../../runs/20261207-login-hero-data/acceptance/README.md（独立SQL/RPC测试），unity-result.txt（真实Home），HomePartitionProbe.cs.txt（归档探针），compile.json、console.json、code.json、architecture.json。首次探针等待取消只等固定一帧，早于LoginEntryReset；修正为等待业务完成条件后全流程通过。

未覆盖：真实远端HTTP/TCP服务器、多角色阵容、装备修改协议。现有单角色全部已定义持久化字段已覆盖，不代表全产品完成。
