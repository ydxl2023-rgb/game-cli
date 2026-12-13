# Battle / Render 开发接入契约

阅读基线：2026-12-02。用户新增了两个库并要求先阅读；以下区分当前源码事实与后续开发建议，不把未实施能力写成完成项。接入前重新检查源码变化。

源码位于目标 `client/Assets/Scripts/Systems/Fight/Battle` 和 `Render`。这是用户新增的库布局，不因通用系统目录规范擅自搬动。

## 当前事实

- `oathx.battle.asmdef` 禁止 UnityEngine 引用。XFightSystem 管理多个独立 IFightRuntime；它是库对象，不是业务 RuntimeSystem，不应直接填入 FunctionSystem 启动表。
- 创建后 initialFrame 为 tick0 的 Spawn；SubmitInputs 接收完整输入帧，复制并按 actorId 排序；拒绝未知/重复角色和已提供或已模拟的 tick。缺失下一帧时 TryStep 返回 false。
- 当前“完整”是调用方提交契约，不要求每个角色都有输入；未列出的角色不移动，空输入列表也可以推进 tick。
- 当前输入仅为 XZ 位移，所有角色初始坐标为零；没有属性、技能、伤害、AI、碰撞、胜负或奖励规则。
- 当前输入位移、Runtime 位置、RenderCommand 和 Actor 时间/属性统一使用 Maths/fp 的 f64（Q32.32）；旧 Fix.cs 已删除。位移累加使用 checked 原始值加法保留溢出报错，先完整计算再提交，避免部分位置更新。其他数学运算遵循现有 f64 库语义，不宣称与旧 Q16.16 Fix 的取整/溢出行为一致。
- FightFrame 输出 Spawn/Move/Despawn。Render 依赖 Battle，单个 XFightRenderer 绑定一个 fightId、场景 root 和共用 prefab；要求从0开始连续 Apply，不接受跳帧或其他战斗帧。
- 渲染接收 Battle 的 f64，通过其 Float 属性转换后赋 Unity Vector3/localPosition，保留 prefab 的 Y；不再除以旧 Fix.scale。没有插值、独立角色资源映射、动画特效或通用 Dispose；宿主负责完整应用最终 Despawn 或清理所拥有的视图。
- 创建、输入、推进、销毁由宿主串行调度；Render 的 Unity 对象操作在主线程。当前代码不等于已实现网络帧同步、回滚或跨平台确定性证明。

## 后续角色与战斗迁移

### 2026-12-02 Actor 结构增量

用户后续确认取消 Property/Buff/Skill Set 类型；IActor 集中管理数据，持有 friends/enemies 与可选 IAIAgent，不持有 Runtime/Context。Update 仅接收 f64 deltaTime。技能与 Buff 操作集中在单文件 ActorUtility.cs，不拆 partial，不提供工具类 Tick/Update。本轮不实现伤害。

已增加 IActor/XActor、Property/IPropertyModifier、IBuff、ISkill、IAIAgent、ActorUtility。Runtime 按固定步长驱动 Actor，并在注册、移除、换阵营时更新对称关系。原有仅位移输入/渲染链路保留；技能施放、AI 决策、周期效果和伤害仍未实现。详细边界见产品 migration/modules/actor-structure/README.md；验收证据见 runs/20261202-actor-structure/。这些事实补充上方初始阅读基线。

先从旧 Lua 和配置提取“输入、条件、状态变化、结果、展示”的行为映射，再按现有库边界扩展：战斗数值与规则进入 Battle，模型/动画/特效进入 Render，应用系统负责配置、场景、输入与生命周期的编排，UI 发意图。

新增机制先定义输入与输出契约，避免逻辑读取 Transform、Animator、Time.deltaTime 或用渲染回调决定伤害结果。定点并不自动保证确定性：随机种子、实体遍历、目标选择、取整和时间推进仍需明确并验证。

优先实现用户指定的最小完整切片，不预建无调用者的庞大框架。扩展后按实际变更验证：同输入序列复现、多实例隔离、缺帧等待、非法输入、销毁后行为、数值边界，以及视图同步与清理。第三方数学库依赖以 `Maths/fp/IMPORT.md`、许可及上游版本记录为准。

## Pathfinder 与共享数学（2026-12-02）

用户确认采用自定义定点网格标准 A*，不用 NavMesh。新增 LocalPackages/com.oathx.pathfinder，Runtime无Unity引用，Editor从Terrain/Collider烘焙单层XZ网格。Maths/fp已从Battle目录移入LocalPackages/com.oathx.maths/Runtime/fp，程序集oathx.maths，保留Oathx.Battle.Maths命名空间，Battle和Render显式引用。禁止复制第二份同名数学类型或让寻路包反向引用Battle。菜单与限制以pathfinder包README为准；该库未接入Actor移动闭环，不能据此声称Home已可寻路。

## Home 移动与 Input 增量（2026-12-03）

上方未接 Home 移动的历史状态由本节更新。IActor 新增 input/SetInput，AIMaster 接收目的地/停止，AIInput 包装 IAIAgent；旧 aiAgent 兼容属性映射到同一输入，不双重更新。输入持 Actor，不持 Runtime。更换释放旧输入，同实例不重复设置；Runtime 移除/销毁释放输入。

HomeWorld 是场景宿主，按配置创建独立 Runtime 和 PathfinderService，把定点导航位移提交到 Battle，再由 Render 消费帧。HomeReady 必须等角色创建完成。相机跟随表现对象，保持已批准角度；退出释放场景所有权资源。原导航数据仅作为离线网格来源，运行时没有 NavMesh。

本轮 HeroEntity 仅提供持久身份和模板移动速度，尚未完成全部属性/技能/装备效果到 Actor 的转换。AIInput 的存在不代表自动战斗或 AI 移动命令已实现。验证范围见产品 runs/20261203-home-runtime/README.md，不据此宣称 Player/手机触控或网络锁步已验收。


### 手动直移修正（2026-12-03）

用户明确摇杆/键盘不调用寻路。AIMaster的SetMoveDirection/TryGetMoveDirection持久方向输入与SetDestination互斥；Home用固定dt调用统一服务MoveAgent，仅扫掠检测网格阻挡并提交Battle位移。松手与Input替换调用StopAgentImmediately，保持当前自由坐标。点击目的地仍走A*，不可再次把摇杆转换成短目的地。对应修正台账R10及产品runs/20261203-home-direct。

## World / Battle.Render 边界修正（2026-12-04）

用户要求用IWorld抽象世界，HomeWorld封装Battle并输出帧，渲染库改名Oathx.Battle.Render。以上HomeWorld兼任MonoBehaviour、动画/插值留宿主的描述已被替代：HomeWorld现在为纯逻辑IWorld实现，HomeSceneHost负责Unity资源/输入/时间调度；场景组件GUID保持。World通过frameProduced输出有序FightFrame，不持有Renderer。Render的ActorShape参考旧XUnitShape表现接口，执行Pose/Locomotion/PlayAnimation并完成插值、转向与Animator。不得把NavMesh、目标选择或伤害重新放入Shape；逻辑不读取Transform/Animator。手动操作仍直接MoveAgent不寻路。完整旧特效/附件/战斗技能未在本轮迁移。

## PlayWorld 组合入口（2026-12-04，最新目录与类型约定）

用户确定删除 HomeService/WorldService，并取消 IPlayWorld 接口。只保留应用层 PlayWorld : XActionStateMachine，HomeWorld 直接继承 PlayWorld。基类放 Systems/World/PlayWorld.cs；每种世界独立子目录，例如 Systems/World/Home，包含 HomeWorld、HomeLogicWorld、HomeRenderWorld、HomeCamera、HomeSceneBindings、MasterActorFactory。未来新增世界使用 Systems/World/<世界名>/，不恢复 Fight/World 或 IPlayWorld。HomeSystem 和 HomeEntity 留在 Systems/Home，前者持有 HomeWorld 句柄；ILogicWorld/IRenderWorld 仍保留在 Battle/Render。世界生命周期、资源所有权和纯逻辑边界不因目录调整改变。移动脚本通过 AssetDatabase 保持 GUID。

本地Core的XActionStateMachine原先继承MonoBehaviour，已在rpg3x快照改成普通C#并验证状态栈及重入。时间唯一入口GamePlugin->活跃RuntimeSystem.Update->HomeSystem->HomeWorld；固定步逻辑与显示插值在组合世界内调度。异步关闭必须等待加载完成和场景卸载，closed后System才释放句柄；不得两个协程yield同一个AsyncOperation。验收见runs/20261204-play-world。

## 旧状态与初始化约束（2026-12-04，覆盖通用五状态）

用户要求状态及初始化参考旧工程。已读取XFightLogic.lua与define_enum_const.lua，PlayWorld仅注册Load/Ready/Fight/Dead/Reset/Over六组Enter/Update/Exit，None表示尚无活动玩法状态。构造仅注册，Start先准备持久英雄再进入Load；sceneLoadComplete、fightWidgetComplete、herosComplete、preloadComplete均真实完成才Ready。基类Ready不自动Fight，Home参考XFightCopy在Ready调用Run，Fight入口才绑定手动输入。资源关闭使用独立isClosing/isClosed与closed通知，Over不是销毁状态。死亡/重置/结算尚未实现，不把空扩展回调说成完整迁移。产品差异和逐方法映射见migration/modules/legacy-world-states。


## 三层世界状态归属（2026-12-04，覆盖四加载标志归属）

PlayWorld 只协调玩法状态与两侧就绪，不持有 sceneLoadComplete/fightWidgetComplete/herosComplete/preloadComplete。HomeLogicWorld 用 Created/Initializing/Ready/Running/Paused/Stopped 管理纯逻辑生命周期，Start 准备初始帧并停在 Ready，Run 后才推进。HomeRenderWorld 独立状态机管理 Created/Loading/Ready/Running/Unloading/Closed/Failed，加载场景、控件、角色表现与依赖并负责卸载；Pause 返回 Ready 保留资源。逻辑角色初始化和角色表现加载必须分开，不能用一个 herosComplete 代表两侧。

HomeWorld 通过 HomeRenderWorld.Load 接收场景绑定导航的纯 GridMap 数据并启动逻辑，转发初始帧后等待两侧 Ready；Home 在 Ready 调用 Run。Fight 退出暂停两侧，进入失败回滚已启动部分。销毁先发布逻辑最终帧再释放渲染，等待 render.closed 才通知组合世界 closed。HomeSystem 仍只持有 HomeWorld，不增加 HomeService。XFightRenderer 是底层帧执行器，不再承担 IRenderWorld 的资源状态。见产品 migration/modules/world-lifecycles。


## LogicWorld 合并 Runtime（2026-12-04，覆盖独立 IFightRuntime）

用户确认逻辑世界与 Runtime 职责重叠，删除 IFightRuntime/XFightRuntime 及无调用者的 IFightSystem/XFightSystem。ILogicWorld 生命周期统一 Startup / Update(f64) / Shutdown，LogicWorld 为纯 C# 通用实现，集中维护工厂、角色、友敌关系、输入帧和输出帧。HomeLogicWorld 继承它，不再持有第二个运行时；HomeWorld 继续协调逻辑与渲染。

工厂使用 IActorFactory，入口 RegisterActorFactory/UnregisterActorFactory/AddActor/DestroyActor/FindActor/TryFindActor。同类型工厂不重复注册、有存活角色禁止注销，角色 ID 世界内唯一。世界解除 Input、角色关系，创建工厂仅释放自定义资源，不能重复释放 Input。Home 注册 MasterActorFactory 创建 Battle.MasterActor；主角不依赖 Unity/HeroEntity，仍可 SetInput 切换控制方式。初始 tick0 包含角色创建与 Pose，Startup 不额外执行角色逻辑 tick。FightFrame 协议独立在 FightFrame.cs，仍由渲染接收。应用框架 RuntimeSystem 与已移除的战斗 Runtime 无关，保留原应用更新入口。证据见产品 migration/modules/logic-world-merge。


## Battle / Render 格式验收补充（2026-12-04）

用户再次要求纠正代码排版。按共享规范将自动属性声明和 `{ get; ... }` 分为两行；显式 get/set 的执行体使用正常多行缩进。长布尔表达式的 `&&`/`||` 放在续行开头，校验/准备/修改/通知之间按职责分组。世界生命周期重写排在普通 public 方法之前，不能为迁就检测器漏识别而违背规范。表达式 lambda 与扩展方法的 `this` 接收者不属于表达式体方法或同名参数消歧。

专项检查入口：产品 runs/20261204-battle-render-style/Audit（Roslyn，检查属性/访问器/控制语句排版、void returns 注释及令牌一致性）；check_lifecycle_order.py 覆盖世界生命周期顺序正反例。它们不替代人工职责分组和注释准确性审查。FightInput/RenderCommand 是只读帧协议，保留构造与不可变性；不可为了普通可写 DTO 的初始化器格式引入可变帧数据。

## 战斗外 UnitEntity（2026-12-04）

HeroEntity 现继承 UnitEntity : XEntity，基类使用 XNumerical/Entity.Property 初始化旧编号属性及派生值。读取真实数值使用 GetPropertyValue(UnitProperty)，GetProperty/CopyAttrs 是编码值快照；数值 base/add 100 倍、计数不缩放，mul 百分数。构造、升级和存档恢复重建基础属性，仍保留 HeroData v1。装备/天赋效果与完整 Actor 属性转换尚未接入；Home 只改为消费实体移动速度。详见产品 migration/modules/unit-entity/README.md。

## Hero 子实体（2026-12-04）

HeroEntity 的装备/技能/天赋运行态改为 ItemEntity/SkillEntity/TalentEntity 私有字典；HeroData 仅是兼容 v1 的存档 DTO。查询返回子实体副本，修改通过 Hero.SetEquipment/SetSkillLevel/SetTalentLevel 提交完整验证，不能直接绕过槽位与技能许可规则。装备 guid 和所有词条扩展无损保留，Talent rank0 无等级模板。此次不迁入冷却、施法、事件或装备/天赋效果；详见产品 migration/modules/hero-items/README.md。

## ItemEntity 成员约束（2026-12-04，用户纠正）

ItemEntity 的业务状态使用明确成员或框架加密属性，禁止以 JObject/JToken 或字符串索引容器充当业务数据模型。当前使用普通标量及类型化词条数组，不宣称已加密。Capture/构造采用 ItemData，复制逐成员执行；JSON 仅在 ItemSchema 存档边界转换。未知顶层旧扩展仅保留opaque文本用于无损保存，不能承载或覆盖已知属性。验收须检查无JSON运行态字段及真实旧词条结构，不能以任意JSON透传替代业务建模。详见产品 migration/modules/item-members/README.md。

## SkillEntity / TalentEntity 成员约束（2026-12-04，用户纠正）

技能与天赋实体同样禁止 JSON 业务状态及 JSON 复制。当前 configurationId/level 为明确成员，Copy/Clone 直接构造实体；GetConfiguration/GetAttributes 直接返回仅含私有setter标量和字符串的生成配置行。若这些配置新增可变集合，应重新检查读取所有权，不能恢复序列化复制。配置原有表达式字符串及 HeroData 存档边界不属于实体 JSON 容器。

## HomeEntity 持久主角（2026-12-04）

HomeEntity由[Initialize]/XEntityManager创建，首次进入按现有配置与存档InitializeHero，持有已解锁的玩家Hero。HomeWorld不再创建或销毁Hero，查询HomeEntity并使用其hero数据创建场景MasterActor/AIMaster；退出SaveHero后释放场景Actor，重进复用持久Hero。应用实体关闭时才DestroyHero。HomeSystem仍只保留HomeWorld句柄。沿用既有StorageKey/v1存档，禁止因为场景重建而重置成长或装备GUID。详见产品migration/modules/home-entity/README.md。

## SQL 存储基础（2026-12-04）

新增com.oathx.sql提供独立SQLite连接、参数化执行、事务和迁移，纯C# Runtime不依赖Entity或Unity。当前HomeEntity/HeroStore仍按原文件存档运行；不得把库接入等同于LocalServer/RPC或数据导入完成。后续由LocalServer工作线程持有数据库、主线程更新Entity；事务使用同步回调，禁止事务内async或等候同连接其他线程。定点数存Int64 raw，禁止隐式decimal转浮点。支持平台及验收以包内README为准。

## LocalServer 数据权威（2026-12-04，替代上述 Home 文件流程）

GamePlugin 启动 IGameServer/LocalServer，XLocalRpc 专属工作线程持有 SQLite，EnterHome 创建/导入或读取服务端 Hero。HomeWorld 的 Load.Update 在主线程消费响应，HomeEntity.ApplyHero 保留已有 Hero 引用并更新数据；完成后才创建表现与逻辑世界。HomeEntity 不再 InitializeHero/SaveHero，不允许通过场景关闭把客户端任意状态覆盖回数据库。已有文件仅在数据库无 Hero 时导入，成功后保留原文件。当前只有初始创建/读取命令，成长、装备和奖励修改必须另增验证后的服务端事务命令。见产品 migration/modules/local-server/README.md。

## 统一 XRpc（2026-12-04，用户纠正并替代上述独立通信入口）

所有业务访问统一生成 XRpc；[RpcInterface] IXRpc 声明协议，LocalServer 实现同一接口，XRpcRemote 为生成远程客户端。XRpc.Initialize 绑定句柄，Shutdown 仅清空；生命周期由 GamePlugin 管理。禁止恢复 IGameServer/GameServer/XLocalRpc 第二套通信入口。数据库专属线程及回主线程队列是 LocalServer 内部实现，由主线程 Update 泵响应。原 RpcOfflineCallLocal 标签通过 XNetRpc.RegisterOffline/CallOffline/UnregisterOffline 实际生效，CallLocal 仍保持客户端回调语义。切换句柄不代替原网络会话配置，不中断在途请求；远端协议必须与 IXRpc 一致。详见产品 migration/modules/local-server/README.md。

## 原 RPC 发送职责与会话切换（2026-12-04，用户再次纠正，覆盖上述统一接口句柄方案）

权威示例为 G:/Untiys/UnityRpcExample/Assets/MsgPackExample。WidgetGenerator 仅针对 RpcClientCallServer 生成发送代码，不应生成业务实现绑定、Initialize/Shutdown 或 XRpcRemote；本产品已恢复其 development 原版源码。XRpc : Rpc 仅给原生成静态发送入口提供产品名称。运行时 XNetRpc.BindSession 把协议 Tcp 通道绑定 XLocalSession(Type=Local)，本地会话解码后调用所属服务器的 RpcOfflineCallLocal 方法；远程仍按原 Socket session 发送。客户端回应使用 RpcServerCallClient 注册和 XNetRpc.Update 分发。LocalServer 内部管理SQL线程，不另建RPC体系；所有委托回调不进入线协议。详见产品 migration/modules/local-server/README.md；前文 IGameServer/XLocalRpc、生成接口句柄和global CallOffline 都是已废弃历史。

## 本地登录授权（2026-12-04）

用户要求参考rts3x HTTP登录结构。rpg3x已改为ReqHost→ReqLogin→LoginSucceeded事件→Master加载Home；不再点击即请求进入Home。LoginEntity保存当前pid/时间/token，Home请求携带授权。LocalServer只有成功校验发现票据并提交schema2账号后才授权；HTTP callback仅控制流不序列化，使用原生成HTTP声明，不扩展生成器职责。本地为单游客profile，真实远端未接入。详见产品migration/modules/local-login/README.md。

## Rpc 与 DataBaseService（2026-12-04，最新用户结构）

删除 XRpc，直接使用生成 Rpc；所有协议集中 Systems/Protocols/Protocols.cs。LocalServer 只负责必要生命周期和协议实现，直接 Rpc.Post 到原 RPC 接收队列。DataBaseService 统一创建、迁移和访问数据库，删除两个 Repository，不再保留 LocalServer 工作线程/完成队列。当前同步 SQL，客户端仍在 RPC Update 应用回复。前文 XRpc、Repository、worker 是历史结构；以 rpc-protocol Skill 和产品 migration/modules/local-server-simplify 为准。

## 服务器初始化常量（2026-12-04，最新纠正）

服务器安装只装配服务与通信，不依赖 HomeRuntimeSetting 或创建临时 HeroEntity。产品常量统一 config/propConst.xlsx；初始 Hero ID/等级与 Home 场景参数分开。首次登录在数据库事务内初始化账号与缺失角色，已有角色不重建；EnterHome 只读取授权角色。DataBaseService 构造只收数据库路径，旧 JSON 导入必须显式触发，不混入安装。详见产品 migration/modules/server-initialization。

## 公共摇杆（2026-12-04）

HomeJoystick 已抽取为 Systems/Common/UI/UIJoystick.cs，预制为 Assets/Data/Widgets/Common/Micros/Joystick.prefab。组件只输出 pad-local axis、pressed、pressedChanged，提供 Cancel/BlocksPointer，不依赖 Home、Battle、Actor 或相机。主场景与未来战斗各自消费输入、转换相机方向、驱动角色并管理实例和订阅；不复制摇杆实现、不增加空接口或继承层。HomeWorld/HomeRenderWorld 已使用公共组件。移资产保留GUID及序列化字段。

Unity脚本改名并移动后，除GUID外必须实际核对预制实例的序列化引用；遇到源资源引用存在但导入缓存失效，重新导入关联预制/场景并验证，不在运行时增加查找补丁掩盖资源问题。

## 2026-12-07：渲染归入客户端程序集

用户确认取消 rpg3x 独立渲染程序集。IRenderWorld.cs、ActorShape.cs（含 IActorShape）、XFightRenderer.cs 位于 client/Assets/Scripts/World/，编译到 Assembly-CSharp；删除 Systems/Fight/Render 和 oathx.battle.render.asmdef。保留 Oathx.Battle.Render 命名空间只是源码组织，不代表独立库。禁止重新创建独立渲染 asmdef/包。

世界集成 PlayWorld/HomeWorld/HomeRenderWorld 仍位于 Systems/World；本次仅迁移渲染接口与公共实现。Oathx.Battle 仍是独立纯逻辑程序集，帧协议留在 Battle，渲染消费它，不引入反向依赖。资产迁移通过 AssetDatabase 保留原脚本 GUID，不改变现有接口及动画逻辑。

## 2026-12-07：世界改为基类与虚方法

用户确认：PlayWorld、VirtualWorld、DisplayWorld 直接继承 XActionStateMachine，不再保留 ILogicWorld/IRenderWorld 或新的世界接口。HomeVirtualWorld : VirtualWorld；HomeDisplayWorld : DisplayWorld；PlayWorld 持有 virtualWorld/displayWorld 基类句柄。LogicWorld/RenderWorld 及相应状态枚举、Home 子类已改名。

VirtualWorld 在 Battle 内保留角色/工厂/帧管理和 Update(f64)，由状态机管理 Created/Initializing/Ready/Running/Paused/Stopped，state 从 GetCurrentState 读取，不维护第二套状态字段。Battle 引用 Oathx.Core 以继承原有纯 C# XActionStateMachine，仍保持 noEngineReferences；不将定点步长转换成 float。DisplayWorld 位于 Scripts/World，共享状态注册、Run/Pause、失败与关闭通知；Home 子类重写帧消费、显示更新和资源释放。公共行为使用 virtual，必须由子类提供的显示操作使用 abstract/override，不恢复接口包装。

本条覆盖前文世界接口约定。保留 Home 实际场景加载/释放及帧消费顺序；未新增世界防御标记。

## 2026-12-07：外部配置与统一生命周期

PlayWorld、VirtualWorld、DisplayWorld 的初始化入口统一 Startup(WorldConfigure configuration)，更新为 Update，释放统一 Shutdown。删除世界的 Start/Close/Dispose/Load 旧入口，不添加兼容别名。虚拟世界保持 Update(f64)，显示世界保持 Update(float, float interpolation)，PlayWorld 保持 Update(float)。Shutdown 的返回不代表 Unity 异步卸载结束，完成仍通过 closed 通知。

WorldConfigure 位于 Battle，包含 fightId 与 f64 deltaTime，不引用 Unity。HomeSystem 读取配置表构造 HomeWorldConfigure（场景、角色、出生点、tickRate），计算定点步长后传给 HomeWorld；HomeDisplayWorld 使用同一配置。导航和服务器角色数据就绪后，HomeWorld 构造 HomeVirtualWorldConfigure 并传入虚拟世界。世界内部不自行读取常量或场景配置表，构造函数不再接收世界 ID、步长和出生配置。HomeDisplayWorld 构造函数只绑定场景装配回调。

## 2026-12-07：状态回调显式 bool 结果

rpg3x 本地 Core 的 ActionStateNormal（进入/退出）、ActionStateUpdate 改为 bool，PlayWorld 及 Home 的状态回调同步改为 bool，拒绝处理用 return false，正常完成用 return true。禁止添加 void 适配层丢弃结果。UpdateMachine 返回更新结果，PlayWorld.Update 同步返回 bool；状态变更通知 ActionStateChanged 仍是 void 通知，不是可拒绝的操作回调。

进入回调 false：移除未完成的新状态，不通知其已进入；PushState/SetState 返回 false。退出先移除状态再调用清理，退出 false 表示清理结果失败，不回滚已释放资源；PopState 返回结果。ClearOrBlockState 继续清理快照中其他状态并聚合结果，空栈清理成功；SetState 在清理失败时不进入新状态。Update false 仅报告本次未处理，不隐式退出、重试或添加防御状态。回调自身可能切换状态，必须保留其实际状态结果。

验收覆盖拒绝进入、更新结果、失败退出、重入切换、关闭中的回调及实际 Home 重进；证据 runs/20261207-state-bool。此修改仅作用 rpg3x 的 LocalPackages，不自动修改 development 或其他产品。


## 2026-12-07：按旧 UnitShape 装配角色

- Entity.GetAvatar 只解析并输出外观数据；默认装备 → 当前装备覆盖 → IgnoreParts → 骨架/网格/挂点/控制器。空 Scale 在旧表代表未指定，保留默认 1。副手覆盖主手的顺序必须确定，不依赖字典迭代。
- DisplayWorld 通过公共 ActorShapeFactory 异步装配，完成后 AddShape，再将对应 Actor 加入 VirtualWorld。不能恢复统一固定 prefab 的 Spawn 实现，不能把 Unity 形象放进 Battle Actor。
- ActorShape 管模型、骨骼挂点、动画和姿态插值；旧 Shape 的 AI、NavMeshAgent 和伤害逻辑不迁入表现层。使用控制器已有武器姿态参数，不能把表现参数当作逻辑战斗状态。
- XAvatarSystem 回调给出借用的缓存模板，调用方必须在回调内立即实例化，不能跨 yield 借用可能被 LRU 淘汰的对象。生成网格由缓存与活实例共享，最后持有者释放；不可淘汰缓存时直接销毁仍被实例引用的 Mesh。
- 资源导入先做 GUID 闭包/冲突检查，复用已有包类型及已有资源；用 Unity API 清旧脚本、旧事件和处理材质。检查动画非人形曲线路径是否与最终骨架一致，不只验证 Animator 正在播放。
- 装配验收必须含：外观覆盖/卸装回退、真实蒙皮运动、武器挂接、并发同/不同外观、缓存淘汰后的实例存活、加载中关闭、缺资源失败和最终生成 Mesh 释放。新资源只导入已验证的角色切片，不宣称所有装备均已迁移。


## 2026-12-07：渲染消费合并到 DisplayWorld

按用户要求删除 XFightRenderer（含脚本meta），不保留包装或兼容类。DisplayWorld 直接拥有 ActorShape 字典及 nextTick，提供虚方法 AddShape、Apply、Update、TryGetView、Shutdown。fightId 使用 Startup 传入的 configure，不增加镜像字段；释放状态使用现有状态机，不保留 disposed 标记。

基类 Shutdown 进入 Unloading 并释放所有形象，再调用 OnShutdown；默认直接 CompleteClose。HomeDisplayWorld 仅重写 OnStartup/OnShutdown，处理场景、摇杆、相机和角色资源装配，异步卸载完毕后 CompleteClose。逻辑世界最终 Despawn 帧仍在显示世界 Shutdown 之前消费。

验证：Unity 编译、角色外观、摇杆移动与动画、退出重进、加载取消及失败恢复 PASS ALL；code/architecture检查无issue；Assets内无XFightRenderer源码引用。证据 runs/20261207-display-world-merge。


## 2026-12-07：Home 待机武器脱手的实际复现

独立 Shape 截图不能代替 Home 接入验收。已确认 AddShape 禁用模型、Spawn 再激活会在默认设置下清掉 Animator 的 fight 参数，导致持武器角色退回无武器 Idle。ActorShape 应使用当前 Unity API keepAnimatorStateOnDisable 保留状态；验收必须在真实 Home 中检查 Spawn 后、停止移动后及反复禁用/激活后 GetBool(fight) 与左右手挂点位置。

用户新要求：使用旧已生成的 Heros/Boy01 与 Weapons 资源，内部层级原样迁到 Assets/Data，依赖归 Data/Art 等目录。装备表 Elements 仍指向 XAvatarElement/XAvatarAttachElement .asset，不改成直接 prefab。修改 propCharacter.xlsx/propItem.xlsx 后正式导表；通过 XRes 读取含扩展名的 Assets/Data 完整路径。不要重新创建资源GUID，已导入资源用AssetDatabase.MoveAsset。

配置1646处变更与导出一致性、467项Data资源路径与GUID、真实Home停止移动及3次禁用/激活后持武器待机均已验证。证据runs/20261207-equipment-data与runs/20261207-locomotion-fix。

## 2026-12-07：移动动画验收不能只检查 speed

原ACHero控制器从Fight按speed>0.1进入Run，同时Run在run=false且fight=true时立即返回Fight。ActorShape.SetLocomotion必须同步speed与run（阈值与原控制器0.1一致），停止时清run，不通过逐帧Play重启动画。

真实Home验收应同时检查状态时间连续推进、多个非整周期采样点的实际蒙皮变形、松开输入回到持武器待机；仅检查speed>0或Animator当前状态不能证明动作正常。整周期前后模型姿态可能相同，变形检查需跨多个采样点。此次真实Home全流程PASS ALL，Console错误0。

## MasterActorFactory 归属（2026-12-07）

通用MasterActorFactory与MasterActor共同归入Oathx.Battle，创建MasterActor并安装AIMaster，不依赖Home、HeroEntity或Unity。HomeVirtualWorld只负责注册工厂及按世界配置添加角色、设置出生与导航。不能因Home当前是唯一调用方而把通用角色工厂放回Home目录。

## 登录数据与战斗外实体（2026-12-07）

按用户修正，战斗外实体只管理内存中的角色/道具/技能/天赋；SQL归LocalServer持有的DataBaseService。登录立即返回全量强类型角色图，客户端初始化后才发LoginSucceeded并创建Home；Home不再请求角色快照。协议及验证规则见../../rpc-protocol/SKILL.md的“登录全量初始化与实体边界”。不得恢复Entity直连SQL或ItemSchema的业务JSON转换。

## 玩家数据根 MasterEntity（2026-12-07，覆盖单Hero的HomeEntity归属）

按旧XMasterEntity，MasterEntity持有pid/vip/resources/heros/chapters；HeroEntity拥有装备、技能和天赋。HomeWorld仅借用mainHeroId对应HeroEntity，不负责玩家根数据生命周期。GetHero按持久化ID，GetHeroByConfiguration按配置ID；不可再混用这两种身份。

登录下发MasterData完整图，由MasterEntity.ApplyData初始化所有英雄和章节资源后再进入Home。新玩家服务器建立配置中的锁定英雄目录，仅解锁初始英雄；不得把用户“40英雄”的举例变成默认赠送40英雄。数据库需要支持多英雄所有权，并迁移保留旧单角色及装备数据。旧Master对背包/商店/引导是转发同步，不代表将全部玩法集中进一个实体。

## 技能结束的待机姿态（2026-12-09）

持武器角色结束技能不能强制先Play Idle再由控制器切Fight。实际逐帧复现Attack1→Idle（1帧）→Fight，会瞬时切换武器骨骼姿态。EndSkill根据控制器fight参数选择Fight或Idle；已在退出技能的过渡中时保留原过渡，需要主动结束时沿用0.25秒混合，不能插入无关待机帧。验证需记录攻击结束前后的逐帧当前/目标状态，不能只检查最终已回Fight。Fight本身通过ModelImporter.loopTime开启循环，不能靠每帧Play重播。

## 武器预览切换（2026-12-09）

武器更换必须同步模型挂点、AnimatorOverrideController和由对应动画导出的逻辑技能时间线，不能只换模型或沿用上一武器时长。异步加载完成后先让旧shape消费旧技能End，再于帧边界替换；关闭时拒绝迟到资源。用户本轮选择Q/E快捷预览，禁止因此改写正式装备/SQL，正式穿戴另行接业务。未映射的动作明确不可施放，不借用其他武器攻击。


## 2026-12-09：远程弹道与武器挂点

远程命中必须由Battle定点帧推进，渲染不可通过Collider或动画回调决定伤害。保留原prefab的speed/gravity/trace/lifetime，但旧height是最低高度，不是弧顶。Bullet命中Stop命令必须携带实际接触位置与实际受击Actor，不能只发原锁定目标。43号WeaponMount按旧XActorComponent：41号右武器槽首个装备下查WeaponMount；不存在则使用角色根。不能把43直接当身体骨骼查询。武器预览切换必须选对应角色配置的SkillList和时间线；跨职业预览不写Hero/SQL。新自由弹道扫掠规则与原固定目标结算的区别记录在projectiles模块，不声称完全等价。


### 弹道根旋转适配

原XBulletComponent.Start的LookAt会覆盖预制根旋转；新表现使用外层BattleVisual承载朝向时，实例根必须localPosition=zero/localRotation=identity，保留内部子模型旋转与原缩放。ArrowFire01/ArrowIce01预制根带88.263度历史编辑旋转，不能再叠加到飞行朝向。验收须检查实际实例forward与发射方向点积，并观察截图，不能只检查箭矢存在和位移。


### 世界昼夜表现

昼夜光照消费逻辑WorldTime快照，不能在渲染另起时钟。场景灯光在Home成为活动场景后捕获，退出卸载前恢复；天空材质必须克隆再改曝光，关闭销毁，禁止修改共享原资源。以实际日/暮/夜截图检查可玩性，不能仅凭强度数值通过验收。当前实现以Home独占活动场景为前提。


### 世界时间事件与刷怪

日历事件配置来自propWorldEvent/propWorldSpawn，逻辑以绝对分钟及稳定ID排序执行；条件仅纯查询，动作显式注册到既有定点表达式库，不用Unity时间或任意反射调用。保存时必须原子保存时钟Raw、已消费事件和存活刷怪角色，避免恢复重复刷怪或已消费事件的怪物丢失。当前快照不包含技能/Buff/弹道，不宣称完整战斗恢复。动态Spawn携带actorType，渲染在Ready前预载原作外观并按帧克隆；资源加载异常进入已有Fail生命周期，未就绪逻辑不生成快照，不能阻断退出清理。普通怪物使用UnitEntity属性初始化，不绕过HeroEntity对英雄Type的约束。


### 预载外观克隆保留武器姿态

动态角色不能在Clone中统一播放Idle。原角色表21001以NoWeapon为基础，剑盾装备覆盖控制器；克隆安装独立控制器后必须激活实例、恢复模板fight参数、选择Fight/Idle并评估初始姿态，保持原装备骨骼挂接。单纯检查挂点父子关系或控制器名字不足以证明武器握持正确，须检查首次可见帧动画状态及近景截图。当前31行角色表和原Lua19个运行字段已迁入，不能为修复姿态擅自把角色基础控制器改成某种武器控制器。


### 配置随机刷怪

职业候选来自propWorldSpawn.CharacterIds，逻辑层以独立确定性随机流抽取；不得使用Unity.Random或系统时间在逻辑帧内决定职业。当前每批无放回，超过池容量后再开一轮。角色属性工厂和表现预载必须覆盖整个候选池，不能只初始化第一个职业。随机状态与时钟/事件/存活怪物同事务保存，旧存档升级不丢角色；验收须比较保存恢复后的下一批与不中断抽取结果一致，并实际加载五职业装备控制器。


### 怪物行为树与多角色技能（2026-12-09）

每个怪物拥有独立AIInput/BehaviorAIAgent，世界绑定导航、选目标、施法；Actor不持有世界。技能按角色复制，使用该角色武器对应动画时间线，多角色回调/效果以施法者和执行身份隔离。定点逻辑决定移动与命中，同分目标按稳定ID排序，不能由动画回调结算伤害。

空FrameEffects不代表无普通打击：近战/治疗在逻辑Hit帧按CheckType/Angle/CheckCount处理，Bullet/Check延迟效果不能在发射帧重复伤害。验收分别验证五职业真实扣血、牧师治疗、并发、禁用和死亡；仅动画或单个远程伤害通过不足。恢复AI不是恢复技能冷却/Buff/弹道执行状态。

URP不支持原GrabPass。只给运行时特效实例克隆私有材质，用Opaque Texture Shader适配，原共享材质/Shader不变，实例销毁释放克隆。Home相机需请求颜色纹理；说明额外拷贝成本尚未量化和旧深度淡出未完全复刻，不能宣称零开销或完全同效。


### 逻辑死亡必须通知原角色死亡表现（2026-12-09）

HP归零不能仅停止输入。逻辑世界负责判定死亡，并按角色只发布一次Death命令；先停止存在的导航Agent、中断技能并产生SkillEnd，再发死亡表现，避免技能收尾将Dead覆盖回Fight。通知去重记录不替代HP作为死亡依据，角色释放/世界关闭时清理。对没有导航的召唤或静态Actor不得无条件调用停止导航。

DisplayWorld只消费死亡命令；ActorShape按原控制器清除run/walk/block/stun，恢复播放速度，设置dead=true并播放原Dead状态。禁止逐帧重播、通过动画结束回调决定逻辑死亡，或在本轮加入未经要求的复活/奖励流程。验收需实际自然受击至HP0，检查Dead状态、非循环进度持续推进且不重播、倒地截图、移动/施法禁止，以及怪物同样生效和退出清理。

### 实际命中与受击特效（2026-12-09）

迁移OnAnimationAttackStart不能只保留时间和Hit类型，必须读取原react.hitEffects并预载资源。2026-12-10源码复核纠正：原事件无对象参数时，旧接收方法跳过整段打击；不能生成额外逻辑Hit。攻击者施法特效与受击者命中特效分开。直击只在逻辑目标/距离/角度检查通过后通知表现，用攻击者执行快照解析原效果，挂受击者原骨点，不能在每个挥刀帧无条件闪光。原effect_hit为Center=6、follow=Both；PlayEffectConfigObject(effectObject,1)中的1是资源索引，duration=0表示粒子自然结束，不能硬编码一秒。

弓Attack1的hitEffects为空，ArrowFire01已有bullet_bow_fire_hit，继续在逻辑弹道到达时播放，不在发射帧追加通用特效。治疗不播放伤害Hit。致死命中先Hit后Death，受击特效不改变动画、不覆盖Dead；受击实例不能被目标自身技能结束误清理，世界释放时仍须清理。验收检查实际扣血、命令顺序、粒子实例/位置和截图，不以看到攻击动画代替命中验证。

### 追击重定向保留连续移动（2026-12-09）

追击更新目的地时不要先调用StopAgentImmediately；停止用于技能、失能或取消移动，目的地替换由寻路服务负责。相邻预约段完成后再接新路径，避免目标频繁换格导致怪物反复回格心；无限平滑长段仍立即中断，以及时响应目标转向。

从非格心连续坐标接相邻段时，只有CanShortcut的continuousStart保守扫掠检查通过才能跳过起点格心。不安全的障碍拐角、坡高和四向限制仍走原安全路径。不能直接把所有路径waypoint设为1，也不能仅降低表现转向速度掩盖逻辑反复折返。验收必须包括非格心重定向前进、频繁贴墙追击无反向、长段下一tick改向，以及原多人避让/动态阻挡/确定性回归。

### 静态建筑攻击接入（2026-12-10）

Home建筑沿用原场景模型与占地，不克隆或重设原Transform。BuildingEntity由MasterEntity拥有，BuildingActor属于纯Battle且不注册移动Agent；HomeWorld传入持久化HP及脱离Unity的轮廓数据。近战距离、追击站位与投射物命中使用建筑XZ轮廓，不能用模型pivot或建筑中心替代攻击边缘。远程站位搜索覆盖合法[minDistance,maxDistance]可达区域，不能从最近可走格推导退让方向，也不能只查最小射程附近。

Health/Death来自逻辑；BuildingShape仅做表现。建筑模型pivot可能偏离逻辑中心，弹道表现挂点偏移不能把该XZ差值再次叠到逻辑命中点。当前首座客栈损毁为材质变暗且继续阻挡，并非新废墟模型；平面投射物不支持飞越屋顶。存档必须保留HP0，不可恢复成满血。数据库迁移同时更新可接受版本上限，必须在关闭并重新打开数据库后验收，不能只验证首次保存。

### 角色半径线框只在 Scene 显示（2026-12-10）

用户要求角色周围的红色半径调试线框不得出现在 Game，仅在 Scene 保留。rpg3x 的 XAvatarActor.OnDrawGizmos 按 Camera.current.cameraType == CameraType.SceneView 限定绘制，不依赖用户关闭 Game 的 Gizmos 总开关。既有绿色导航网格和路线显示不受此规则影响。

### 原作属性与正式伤害（2026-12-10）

角色属性必须应用Character.AttrFactor，不能把怪物的原始Attr行直接当最终属性；恢复英雄存档时应用装备main/core/vice及已学天赋Attr，派生五围重新计算且重载不叠加。BattleDamage是纯定点共享结算入口，玩家直击、怪物、弹道、AOE与治疗共用命中/闪避/暴击/格挡/护盾和资源结算。命中失败不能执行命中后Effects；治疗不触发受击Hit被动。

动画必须保留原Normal/Bullet打击类型，先FrameEffects再按类型处理直击，不能用配置是否包含AOE推断。原Fanshaped角度是半角，>=180表示全向。旧Lua实际未消费的event.rate、未加入结果的elementDamage不能擅自启用；源代码错误与帧同步随机流适配单独记录。随机状态保存与SQL版本上限必须一起升级并验证二次打开。公式测试之外，必须验证真实玩家按键施法、怪物攻击与存档恢复。详见rpg3x migration/modules/damage。

### 怪物死亡溶解（2026-12-10）

原XStaticEffect是6秒_Clip0→2 InCubic，噪声裁切加金边，不是粒子散射；Character.Dissolve资源与身体/武器原MainTex一起迁移。私有材质不得污染存活角色或模板，退出需释放。逻辑在固定帧边界移除怪物，渲染只展示溶解，不能以Shader/动画完成回调决定Actor生命周期。玩家与建筑不自动溶解；暂停同时冻结表现和逻辑清理时钟。

### 主角自动战斗与移动优先（2026-12-10）

用户要求默认自动索敌施法、摇杆移动优先、松手恢复。保留AIMaster手动意图，逻辑固定帧推进自动行为；不能靠渲染Update或Animator决定打击。旧主角全场索敌，默认GetPrioritySkill选最短配置CD而非未调用的GetMaxPrioritySkill。手动方向保持直接移动，接管时中断技能并清追击，点击目的地也保持优先至到达。切武器与新学技能必须同步自动技能集合，不能重新启用不匹配武器的历史技能或每帧重置冷却。验收需真实摇杆拖拽与松手、死亡换敌、无敌停止、暂停和换武器自动攻击。

## 2026-12-10：怪物死亡立即释放导航占位

怪物死亡不能继续作为寻路代理阻挡其他角色。HomeVirtualWorld.PublishDeath 保留 StopAgentImmediately 清除 swept 预约，再立即 RemoveAgent；六秒尸体溶解与 Actor 销毁期限独立保留。UpdateMonsters 在导航代理不存在时跳过姿态同步，保留最后位置，不能把缺失状态的默认坐标写回尸体。玩家与建筑不套用怪物移除逻辑。验收应检查死亡当帧可在原位置注册新代理、溶解期间尸体不移位、存活邻居导航及退出清理。

## 2026-12-10：角色圆形脚底阴影与固定太阳

用户决定角色和怪物用黑色圆形面片替代实时轮廓阴影。角色装配完成后统一关闭身体与武器投射；空Shadow配置（当前五职业怪物）使用公共脚底预制，不能只处理英雄。模板克隆和换装同样绑定。共用无光照柔边圆材质，不给每个角色复制材质；怪物溶解使用同一时钟通过实例属性淡出，暂停与销毁同步。面片只随根位置与尺寸，保持世界方向、略高于地面；当前适用平地Home，不声称支持坡面贴花。Home太阳方向固定，保留昼夜亮度/颜色；本轮不改静态建筑实时阴影，不宣称全场景已烘焙。验收需五职业、换装、死亡/暂停清理、同画面绘制统计；统计不能替代GPU时间或FPS结论。

## 2026-12-10：设施NPC与逻辑解锁边界

设施NPC由HomeDisplayWorld预载、按已提交解锁状态显示和释放，不注册战斗Actor或导航代理。暂停必须显式冻结Animator，不仅停止ActorShape.Update。HomeWorld处理交互寻路，进入配置距离后提交RPC；HomeVirtualWorld仅接收独立解锁ID快照供事件表达式IsFacilityUnlocked使用，不在逻辑固定帧查询MasterEntity。可攻击建筑HP与功能解锁独立，世界存档不能覆盖永久解锁。
