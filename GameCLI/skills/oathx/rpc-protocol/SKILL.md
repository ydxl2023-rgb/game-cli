---
name: rpc-protocol
description: 定义和维护 Oathx 通信协议的 Req 前缀命名、发送与接收标签、数据契约及本地/远程会话接入。用于新增或修改 RPC 消息、协议方法、LocalServer 对接及协议审查；不用于一般 UI 命名。
---

# Oathx 通信协议规范

必须遵守 [开发规范](../development-rules/SKILL.md)；会话、解析器和框架具体方法按 [RPC Skill](../rpc/SKILL.md) 阅读目标工程源码。本规范记录用户确认的协议约定，不授权顺带重构其他系统或修改生成器。

## 原始写法依据

登录与 RPC 实现必须参考 [用户原作风格](../references/development/AUTHOR-STYLE.md)：协议人工定义，发送实现才生成；沿用简单的业务步骤和原框架调用。不能因为本地适配而堆叠额外状态和重复校验。当前 Host/Login、Rpc、生命周期归属的明确约定保持。

## 命名

- 请求数据类型使用 `Req` 前缀加 PascalCase 业务动作：`ReqEnterHome`、`ReqLogin`、`ReqEquipItem`。
- 不新增 `EnterHomeRequest` 这类 `Request` 后缀类型，也不写 `RequestEnterHome`、`reqEnterHome` 或 `ReqEnterHomeRequest`。
- 本条针对请求 DTO 类型。RPC 方法名是另一项协议标识：已有 `EnterHome` 方法保持 `EnterHome`，不能仅为类型改名将其改为 `ReqEnterHome`；原库会根据方法名计算 hash。
- RPC 方法名使用业务动作、不带 Req：`Host`、`Login`、`EnterHome`；请求 DTO 仍为 `ReqHost`、`ReqLogin`、`ReqEnterHome`。声明、发送、服务处理、客户端接收及回复名称必须同步。
- 成员名沿用 camelCase，如 `requestId`、`characterId`；不把 `Req` 前缀加到局部变量或字段上。
- 响应和服务端推送前缀本次未指定，沿用目标项目已确认的约定。不得将 `Res`、`Rsp` 或 `Ntf` 的个人偏好写成用户要求，也不随请求类型改名批量重命名响应。

## 原框架职责

权威使用示例：`G:/Untiys/UnityRpcExample/Assets/MsgPackExample/MsgPackExample.cs`，同时读取该工程 `XMsgPackParser.cs` 和相关 RPC 实现；当前产品使用的具体 API 仍以目标包源码为准，示例工程只读。

- `RpcClientCallServer` 标记发送协议。WidgetGenerator 只根据该标签生成调用原 RPC 发送/Socket 会话的方法体；不得为接入 LocalServer 添加业务接口句柄、服务装配、Initialize/Shutdown 或 XRpcRemote 生成机制。
- `RpcServerCallClient` 标记客户端接收处理方法，由原 RPC 注册与 Update 分发；不要把发出消息等同于完成业务。
- `RpcOfflineCallLocal` 标记本地服务器处理方法，其注册与分发属于运行时/本地会话。先核对目标包是否实际实现，标签存在不等于处理链路已存在。
- 本地与远程选择放在运行时会话装配处，不能通过改变业务协议或扩展生成器职责实现。业务使用生成的 Rpc；LocalServer 实现协议，DataBaseService 负责本地数据库创建、迁移与访问，生成器不负责它们的生命周期。
- 请求与响应在线协议中只传可序列化数据，不传 Action、Task、Unity 对象或活 Entity。已有 HTTP API 的回调是客户端控制流，不是待序列化的协议参数；不要为统一命名顺带重写已存在的 HTTP 机制。

当前 rpg3x 的最小声明（发送实现由原生成器产生，不手改生成文件）：

```csharp
[RpcInterface]
public interface IRpcInterface
{
    /// <summary>Request the authorized Home hero.</summary>
    /// <param name="request">Serializable request data.</param>
    [RpcClientCallServer(XRpcType.Tcp)]
    void EnterHome(ReqEnterHome request);
}
```

用户最新约定（2026-12-04）：rpg3x 删除 XRpc，直接使用生成的 Rpc。协议声明、请求与响应类型集中在 `Assets/Scripts/Systems/Protocols/Protocols.cs`。不要恢复 XRpc 别名或 LocalHeroRepository/LocalAccountRepository 层。

LocalServer 除生命周期外只承担协议实现；回复使用同一个 partial Rpc 的 Post 方法投递原 XNetRpc 接收队列，不维护第二套结果队列。Rpc.Post 是手写 partial 扩展，发送实现仍由原生成器生成，不手改生成结果。DataBaseService 直接封装 SQL，不把旧 Repository 改名后继续包装。

本地单参数 HTTP 协议处理器通过 Rpc.Post 回复，客户端传 null 回调并使用 RpcServerCallClient 接收；非 null 回调在执行前明确拒绝。原双参数本地 HTTP 处理器和远程 HTTP 回调能力保留。Tcp/Http 逻辑通道仍在启动装配时绑定本地或远程会话。

## 客户端 RPC 接收返回值

业务代码中带 RpcServerCallClient 标签的方法统一返回 bool，并填写 returns 注释。正常接受或完成当前同步处理返回 true；拒绝、忽略或处理失败返回 false。不为返回 bool 新增检查或异常包装，沿用现有业务分支。异步流程的 true 仅表示当前步骤已接受，不表示最终完成。

当前 XNetRpc 通过 MethodInfo.Invoke 调用并忽略返回值，bool 不会自动回复服务器、不阻断其他接收者，不修改派发器或 WidgetGenerator。此规则针对客户端接收处理，不把 RpcClientCallServer 发送声明、HTTP Action 回调或 RpcOfflineCallLocal 服务方法机械改为 bool；它们继续遵循各自签名契约。

验收人工核对全部 RpcServerCallClient 方法的 bool 签名、各分支语义和 returns 注释，再运行实际协议收发；不只检查编译。

## 本地服务器所有权（最新用户约定）

- 持有关系固定为 `GamePlugin → LocalServer → DataBaseService`。GamePlugin 只持有服务器，不声明数据库字段、不创建或释放数据库服务，也不读取数据库文件名。
- GamePlugin 只提供平台存储根目录和客户端版本，负责服务器生命周期及 RPC 会话装配。LocalServer 从 propConst 读取数据库文件名，创建私有 DataBaseService，并在 Dispose 中释放，重复关闭应安全。
- 服务安装不得创建临时 HeroEntity 或读取 HomeRuntimeSetting。初始角色 ID/等级来自产品 propConst，仅在登录事务创建缺失角色；已有数据不覆盖。
- 验证不仅检查字段移动，还要覆盖关闭释放、重复关闭、失败清理和重开数据保留。不要将这些产品边界推广成禁止其他工程依赖注入的通用规则。

## System 协议生命周期

GamePlugin 重写 Load(Type)、Load<T>()、Unload(Type)、Unload<T>() 与 UnloadAll，统一管理 System 的 RpcServerCallClient 注册。加载顺序为 Install → RegisterProtocol → Active；停用后必须注销，再 Uninstall。业务 System 不再自行 RegisterProtocol(this)/UnregisterProtocol(this)。

泛型入口必须转发 Type 入口，不能绕过策略。重复加载不重复注册；安装/激活失败应清理已注册协议。保留框架延后移除机制：卸载立即注销，集合移除由 Update 完成；移除完成前重新加载明确拒绝，不能返回已卸载对象或让旧删除队列误删新对象。UnloadAll 尽力释放全部模块并清空待移除队列，即使某模块清理失败也不能跳过其他模块。

HomeWorld 等非 System 的动态对象，仍按自身生命周期注册和注销，不移入 GamePlugin。注册范围与对象所有权一致。

## 修改流程与数据契约

1. 核对发送声明、服务处理、客户端接收、解析器、会话绑定和现有协议编号。命名改动优先限制在用户指定的类型与实际引用。
2. 请求字段只表达业务所需输入；身份关联、错误码及响应数据沿用现有契约。已明确约定的并行请求才使用 requestId 关联；LoginSystem 已按用户要求取消额外请求跟踪，不因本条恢复。
3. 服务端完成业务校验与持久化后投递结果，客户端在主线程应用实体变更。当前本地 DataBaseService 同步执行，LocalServer 不另建工作线程；将来若确需异步存储，也不能由存储线程直接更新 Unity 或客户端 Entity。
4. 检查序列化兼容性：DTO 类型改名可能影响带类型名的序列化器、反射配置或其他语言代码；方法名和显式 hash 改动则可能改变协议编号。未核对之前不要声称改名不影响协议。
5. 同步当前实现、可执行验收及当前使用文档；过往运行证据可以保留历史名称并注明已被替代，不批量改写旧证据。不要为纯类型改名迁移 SQL 或重置玩家数据。

## 验收

- 类型与引用一致，代码/架构检查及编译通过。纯命名调整复用现有测试，不新增只匹配命名文本的测试。
- 修改通信行为时，验证真实生成发送入口、数据序列化、本地处理、响应分发、订阅注销与关闭重启；精确数值和大消息按实际数据覆盖。
- 本地链路通过、记录型 Socket 替身通过和实际远端服务通过分别报告；不得互相替代。

## 命名空间核对（2026-12-04）

协议接口与 DTO 本来就是人工声明，生成器只补发送实现。当前部署 WidgetGenerator 的最小编译验证：DTO 可以放在命名空间，生成参数保留限定类型；IRpcInterface 直接放入命名空间会失败，因为生成的 RpcInterface/Rpc 位于全局空间且接口基类使用短名称。完整协议命名空间需要修正生成器的命名空间输出，不能仅包裹手写文件。此轮只确认边界，未修改生成器或给产品加入命名空间。证据见产品 runs/20261204-protocol-names/namespace-probe。

本地存储的同步事务结果优先直接使用 Transaction<T> 返回，命名读取方法可写 database.Transaction(Read)，不要仅为取结果建立闭包外变量。事务委托表示同步执行范围，不是异步调度；保留提交后才返回、异常回滚和一致性读取。

## 登录全量初始化与实体边界（2026-12-07）

ItemEntity、HeroEntity、SkillEntity、TalentEntity是战斗外内存实体，不读写SQL。LocalServer通过DataBaseService读取服务器数据，客户端通过RPC获得强类型快照再初始化实体；禁止把数据库访问移入这些客户端Entity。

当前LoginResponse.data携带ServerHeroData（角色进度、全部已装备ItemData及其属性/插槽/技能/奖励、技能等级、天赋等级、版本）。DataBaseService在登录事务中创建缺失数据并读取完整图，事务提交后LocalServer才投递回复。LoginSystem先验证登录身份，再应用角色图，全部成功后才发布LoginSucceeded。HomeWorld直接使用HomeEntity.hero，不再注册或发送EnterHome取数据协议。

HeroData、ItemData及子数据类型集中定义于Protocols.cs。实体构造/Restore必须复制嵌套集合，不保留协议对象的可变引用。数据库与协议之间不经JObject转换；JSON可用于RPC解析器和已有配置字段解析，不作为业务实体数据容器。删除ItemSchema及无调用方的HeroStore文件存档/ImportLegacy入口，现有SQL表及已存字段保持可读，不重置玩家数据库。

验收：实际生成RPC入口→本地会话→SQL→登录回复；确认Home创建前实体就绪，重复登录/数据库重开不重建装备GUID，数值精度及全部子集合保留，客户端与DTO隔离，失败登录不进入Home。证据runs/20261207-login-hero-data。本次是现有单角色数据模型，不代表未来多角色阵容或远端服务器已实现。

## 登录玩家根数据（2026-12-07，替代单角色回复）

LoginResponse.data改为MasterData，包含玩家pid/vip/mainHeroId、完整heros列表、resources和chapters，以及revision。每个HeroData保留独立heroId、configurationId及其全部装备技能天赋；禁止仍用单Hero或把heroId强制等同配置ID。客户端LoginSystem初始化MasterEntity后才发LoginSucceeded；Home只借用主控英雄。SQL多英雄升级必须保留既有存档并验证回滚，不能删库重建。
