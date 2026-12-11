# 已确认约定与检查覆盖台账

2026-12-09 本轮按已讨论并获授权的方案取消 UIRequestEvent 的 createdFrame 强制要求；当前 Miniwow 没有该字段的消费者，因此不补建。保留 development 参考工程历史字段，不改其他产品；sourceKey 按实际 Widget 类型登记、每次操作新建请求和入队后载荷不变继续适用。规范落点为 [development-rules 的 UI 意图事件](../../development-rules/SKILL.md#systemwidget-与-ui-意图事件)，参考事实见 [SYSTEMS](SYSTEMS.md)。人工核对请求定义、Widget.Send/Post → DispatchRequest → UISender 链路、原载荷和同步/排队时序；现有 verify code 没有 createdFrame 专项检查，不把静态通过当作行为证明。此方案覆盖历史审查中将 Miniwow 缺少该字段列为规范缺口的结论，历史报告保持原样。

2026-12-07 Miniwow用户确认：不得简化原作流程。操作、移动、到达后等待/表现、提交时点及取消清理均须按原方法实现；账本或任务数字通过不能替代过程。仅逐项明确批准的差异可偏离；历史“离线首版”描述不构成批准。规范落点为[Miniwow项目Skill](../../../../examples/unitys/miniwow/skills/miniwow-project/SKILL.md)“原作流程完整性”；验证需保留原作调用链、实际移动/表现录像、提交前后账本及取消清理证据。此条是该产品复刻要求，不把其他产品默认限定为某一游戏机制。

2026-12-02 补充：用户明确禁止将控制条件与执行语句写在同一行，包括 `if (...) throw ...;` 和 `if (...) return ...;`。执行语句必须换行缩进，单语句可省略大括号。已同步 development-rules 的“空行与逻辑分组”；该项现已由 OX033 覆盖；Battle 专项脚本为历史证据，当前规则与正反例见 CodeVerify。

整理日期：2026-11-25。范围为本次对话中用户对 miniwow/GameCLI 的工程、资源、代码、系统和交付要求。此表用于追踪落点，不替代具体 Skill、源码或本轮验证报告。

## 用户原作风格（2026-12-04）

用户要求代码写法、格式和规范与指定参考一致，明确反对无意义防御编程。来源学习、具体约束、格式冲突和人工审核点集中在 [AUTHOR-STYLE](AUTHOR-STYLE.md)，共享开发 Skill 已列为必读。不要只追加历史记录而不更新当前入口；不要将整理规范描述为已经精简业务代码。

## 阅读及维护

- 写代码前读 [共享开发规范](../../development-rules/SKILL.md)、[源码学习入口](README.md)，按模块读对应 Skill；执行 index_sources.py，再核对实际方法。
- 产品当前结构以 [miniwow 项目 Skill](../../../../examples/unitys/miniwow/skills/miniwow-project/SKILL.md) 为准。用户最新决定优先于参考工程和历史文档。
- 新约束同步“要求 → 适用范围 → Skill → 检测实现/测试或人工检查 → 证据”。不能只往 JSON 加描述就宣称自动检测。
- error 是可确定语法违规；review 是需说明语义的候选项。静态通过不等于编译、行为、视觉或架构全部正确。
- 以下编号是文档追踪号。OX/OXA 是实际检测编号；“人工”表示尚无可靠自动证明，不能以检查通过替代。

## 工程、资料和资源

|编号|用户确认的要求|规范落点与验证|
|---|---|---|
|P01|miniwow 位于指定目录，按 development 建立干净独立 Unity 工程|项目 Skill；工程路径/Packages/ProjectSettings 人工核对；不能把参考工程作为写入目标|
|P02|清理旧 DEMO 代码及已授权旧产物，保留原包和研究资料|项目 Skill；历史清理授权不等于以后可删除任意资料|
|P03|建立版本管理，提交不含 Unity 临时文件|项目 .gitignore、AGENTS；检查暂存清单，Library/Temp/Logs/Obj/构建输出不提交；提交/推送须当次授权|
|P04|不能将普通目录拷贝说成 SVN 分支|项目 Skill；根据真实仓库元数据描述；当前 LocalPackages 为独立快照|
|P05|原作是《小骑士冲冲冲》，学习机制并形成可玩 DEMO|项目 Skill、research；原作证据与产品设计分开，不虚称已获得完整代码或服务端|
|P06|提取资源按原始目录存放，完整记录用途、原始路径、哈希、依赖和证据|资源台账/数据库助手；人工抽验可追溯性；未知用途明确标注，不猜测|
|P07|研究/反编译不得修改干净 Unity 工程|项目范围规则；后续明确开发授权只覆盖指定开发任务|
|P08|GameCLI 项目 miniwow 与本地工程绑定一致|AGENTS、绑定工具；Studio 发起任务先查 verified 绑定及 GameCLIProject.json|
|P09|统一 1080×1920 竖屏，Launch/Login/Home 还原原作布局|项目 Skill；Unity 画面及不同纵横比检查，不把横屏模板等比缩小当适配|
|P10|MainPage 更名 UIHome.prefab，理清预制和资源引用|Home Skill、IMPLEMENTATION；原生 AssetDatabase 保留 GUID，Metadata 和配置路径一致|
|P11|按正式资源目录、CLI 制作资产，不手写 Unity YAML|共享开发规范、unity-cli；导入 dry-run、依赖检查、运行视觉验收|
|P12|C# 工程文件随 Unity 导入更新|框架/工具文档；检查 Unity 编译和 IDE 工程同步，不把 .csproj 当业务源文件手工维护|
|P13|HomeSceneCamera 放 Home/Common；场景组件放 Home/Scene。2026-12-08经用户授权按职责迁移后，通用 HomeSafeArea 更名 ViewportSafeArea 放全局 Common；无Home依赖的 OperationArrowRenderer 同归全局 Common|项目 Skill；Home专属目录例外保留，不推广为所有系统必须设 Scene 子目录；迁移依据见 miniwow/tools/home-structure/DELIVERY.md|
|P14|Miniwow适配以锚点、伸缩关系、主要位置和可交互性为准，不逐分辨率逐像素细调|2026-12-03用户确认；[产品Skill](../../../../examples/unitys/miniwow/skills/miniwow-project/SKILL.md)及[适配验收规则](../../../../examples/unitys/miniwow/research/ui-adaptation/ACCEPTANCE-RULES.md)；人工检查1920/2400含安全区的主要边界/真实点击，2160/2340快速几何核对；局部改动按差异复验，不重复各高度完整业务；越界、遮挡、断带和明显变形仍退回，轻微像素差异不阻塞。非通用Oathx产品规则，无新增自动检测声明|

## 编码、格式和工具

|编号|要求|自动覆盖 / 人工边界|
|---|---|---|
|C01|命名、字段私有、序列化引用、英文 XML 注释、参数及返回说明|OX001/003/005/006；OX003 仅覆盖 SerializeField，不全面检查普通公开字段/UI属性；其他封装与注释含义人工|
|C02|VM/UI 分目录；字段→构造→生命周期→公共→私有方法|OX007/009；VM 的 Binding 独占一行 OX004|
|C03|成员前空行、处理与 return 分组、多行初始化前后空行|OX008/010/018；不同职责的语义空行人工|
|C04|ResourceConfigure 使用局部变量，多项初始化多行排列|OX018 检查多行边界、OX019 检查宽度；是否合理拆分仍人工|
|C05|长条件/参数/链式调用换行，默认最多120列|OX019，rules.json.maxCodeLineLength；续行运算符和求值顺序人工|
|C06|一条声明只定义一个字段/局部变量|新增 OX029；包含 for 声明，拆分时保留作用域|
|C07|禁止表达式体；订阅事件禁用 lambda/匿名委托|OX002、OX022；不能将普通 LINQ/非订阅 lambda 全部判错|
|C08|Subscribe 回调必须 On + PascalCase 方法组|OX022；包括非泛型/限定调用的单参数订阅，其他签名人工|
|C09|QueryEntity 结果先存局部，再操作|OX023 覆盖直接成员/条件访问/内联参数；间接包装仍人工|
|C10|参数为 null 时不要无意义返回、兜底或重复抛 ArgumentNullException|OX020 review；可选值、资源失败、正常生命周期缺失可保留，有具体语义即可|
|C11|必需系统/实体安装失败不能装作成功；加载失败明确异常|配置文档、人工；不能把所有 Try 接口普通未找到也改成异常|
|C12|不重复维护 requestedActive、generation、ready 等系统生命周期状态|OX021 检查重复激活守卫；新增 OX030 提示部分字段；ready 是否有独立业务意义、取消机制是否充分仍人工|
|C13|所有应用事件统一 XPluginUtility|新增 OX024 阻止直接 DispatchEvent；FireEvent 同步、PostEvent 排队，时序及间接绕过人工|
|C14|启动与清理成对封装，避免隐藏父类 Install/Uninstall|新增 OX026 检查直接 RuntimeSystem 子类的 OnActive.Run 和非 override 同名方法；完整成对关系、bool 返回及清理范围人工|
|C15|固定业务目的地使用枚举，不用字符串分派|新增 OX025 review 检查 route 与字符串的 ==/!=；switch、别名、字符串常量及契约传播人工|
|C16|固定反馈进入语言表，用生成ID，不使用 home.locked 等业务字符串|OX016 仅提示中文文本；键是否归属语言表、导表链与英文文案人工|
|C17|动画名集中定义在类之前的常量类型中|新增 OX028 review 检查 SetAnimation/FindAnimation 字面量；字段默认值、其它播放 API、常量位置人工|
|C18|场景路径读取 Scene 配置表，不使用路径常量替代查表|新增 OX027 检查 Assets/...unity 字面量；拼接路径、外部变量和实际查表人工|
|C19|每次规则变更必须更新配置、实现、正反例和覆盖说明|RulePolicy 严格要求 OX001–OX035；缺失、未知、损坏配置失败；测试文件见 RULES.md|
|C20|系统间禁止直接引用/缓存具体系统|verify architecture/OXA001 语义检查；反射、接口中转及未解析项人工，不只跑风格检查|
|C21|自有类型、文件和资产按职责命名，禁止工单编号命名；Editor、长期探针、Shader 同样适用|2026-12-02 用户确认；共享开发规范“类型、文件与资产的职责命名”；OX031 整项目检查文件名及 C# 类型，独立于 --system 风格范围；第三方、生成文件、原始证据排除；其他编号格式、职责准确性、Shader 内部名和引用迁移人工复核|

## 插件、系统和运行时

|编号|要求|规范/依据及检查|
|---|---|---|
|A01|GamePlugin 负责基础设施和装配，不直接继承 UISender|Core、CONFIGURATION；GameUISender 独立类放 GamePlugin.cs，和 Loader 同文件|
|A02|GameUISender 不再注入 dispatcher|最新事件入口规则；Send→FireEvent、Post→PostEvent；保留实际 IEvent 契约|
|A03|配置读取参考 development，不自建复杂反射快照/整表防御链|CONFIGURATION；核对 cfgBundle、IConfigData、Excel 字段映射和实际重载|
|A04|InstallSystems 按 FunctionSystem 启动项装配|参考 GamePlugin.InstallSystems；不擅加排序、Distinct 或整表条件链；源表验收承担完整性检查|
|A05|业务系统继承 RuntimeSystem；Load 后自管初始化及资源，随时可插拔|共享规范、Core；不让 Master 操作业务内部 UI/VM 或 Actor|
|A06|Master 启动常驻，只监听并调度登录成功、返回、激活、关闭事件|Master Skill、项目运行时参考；不能因普通业务退出销毁 Master|
|A07|删除 MasterPhase/TryEnter/CompleteEntry 等平行切换状态及系统组合快照|项目参考；不为无独立状态职责创建 MasterEntity；未来玩家数据另按实际需求设计|
|A08|删除 LocalGamePrepared/SessionGameplayChanged 等无需求全局门禁|项目参考；HomeReady 是用户后续明确要求的加载完成事件，不属于被删除的旧事件|
|A09|Launch→Plugin 读表→Load 启动项 Master/Login；登录成功启动 Home|项目 Skill；InstallOnStartup 不等于常驻，不写死系统实例字段|
|A10|Home 激活启动协程，在其中创建 HomeRuntime，Load 状态加载场景和资源|Home Skill、项目参考；异步安装 true 不表示 Ready|
|A11|Home 场景与 UI 真正就绪后发 HomeReady，Master 再卸载 Login|项目运行时参考；失败重置保留的 Login，返回取消加载；运行回归|
|A12|取消 TownSystem，场景运行不是单独玩法系统|项目 Skill；FunctionSystem 不再注册 Town/HomeRuntime；不是要求所有产品禁用 Town 名称|
|A13|HomeRuntime 为状态机；RuntimeManager 单例按类型管理，未来容纳 FightRuntime|GameRuntime : XActionStateMachine，HomeRuntime : GameRuntime；参考 FightRuntime 继承模式，不保留 IGameRuntime 接口|
|A14|退出删除活动注册、释放输入/Actor/UI，异步场景结束后销毁组件|项目运行时参考；DontDestroyOnLoad 不代表跨登录永久存活，运行检查泄漏|
|A15|TownEntity 合并 HomeEntity；TownScene/Navigation 更名 Home 并归 Scene|项目 Skill；保留 GUID；角色数据仍 ActorEntity；场景释放不重置 Home 配置快照|
|A16|BuildingEntity 作为建筑集合，内部实际建筑数据与表现分离|项目规划；尚未实现，不能标成已完成解锁/升级系统|

## Actor、输入及验证

|编号|要求|规范与验证|
|---|---|---|
|R01|每个 Actor 有 ActorEntity 与 ActorShape，数据/显示分离|Actor Skill；集合实体拥有实例，Entity 不持有 Transform/Spine 等表现对象|
|R02|ActorShape 继承 XActionStateMachine，每角色独立状态|Actor Skill；参考 development/Fight 和用户指定 rts3x；核对真实状态比较语义|
|R03|NPC 本轮恢复原作 Spine，不能仅放占位|项目资源证据；不推广为所有 Actor 必须用 Spine|
|R04|可控角色、固定位置摇杆，图像和导航坚持原作数据|项目 Skill/玩家验收；恢复原导航瓦片，不因卡点重烘焙替代原数据|
|R05|手势按下判断 UI 阻挡，捕获后经过其他 UI 不取消，松手归中|玩家运行验收；失焦/暂停/页面关闭仍释放输入|
|R06|学习和引用文档必须先读，不能只列索引就宣称读完源码|development 阅读流程、SOURCE-INDEX/COVERAGE；源码漂移检查只是辅助|
|R07|运行、编译、静态、视觉和独立审查结果分别陈述|各模块验收；不拿旧报告当本次结果，不以 pending 事件当功能完成|
|R08|未授权不提交/推送/发布模板/改原作服务|项目 AGENTS；本次整理不含发布或游戏新功能开发|

## 有效版本与被取代决定

1. `StartHome` → `Install/Uninstall` → **InstallHome/UninstallHome**；最新名称避免父类冲突。不要恢复中间版本。
2. “HomeSystem.OnActive 启动协程”现在通过 `return InstallHome()` 封装；协程仍由系统拥有，停用由 UninstallHome 取消。
3. TownSystem/TownEntity、IGameRuntime、全局 sessionEnabled、MasterPhase 均为历史方案；保留历史研究不等于继续使用。
4. 字符串快捷入口 → HomeShortcut；配置入口字符串 → HomeEntryRoute，配置边界允许保存可读枚举名称，业务层必须类型化。
5. HomeReady 使用 FireEvent 保持当前同步交接；不能因为统一工具入口就把所有事件机械改为 PostEvent。
6. 无依据的代次字段应删除；真正无法取消的旧异步回调仍须解决，但优先使用已有 Coroutine/Widget 加载取消能力，不能把 generation 当模板必备字段。
7. 配置、原图、导航和程序集事实要以当前文件核对；历史教程中 “Town” 或 “先关闭 Login” 不再是 miniwow 当前标准。

## 自动检查的真实边界

2026-12-01 用户确认，形参与成员使用不同且有意义的名字，禁止用 `this.member` 消除同名歧义。开发规范“方法与属性语法”记录示例。oathx-code/12 的 OX035 检查方法及构造函数中的同名形参访问，正反例覆盖直接赋值、转换后赋值、方法、改名形参、注释、字符串、扩展方法和 this 对象参数。嵌套局部参数作用域按规则说明人工复核。

2026-12-08 旅店集成时修正工具覆盖：目标 GameRuntime 的 OnLoadLeave/OnReadyLeave、OnUnloadEnter/OnUnloadUpdate/OnUnloadLeave 是实际生命周期 override，沿既有生命周期优先规则排在普通 public 方法前。oathx-code/13 的 OX007 补齐这些名称；不把同名普通方法识别成生命周期。`clis/code-verify/tests/runtime_member_order.py` 覆盖20项正反例。此为既有约定的检测修复，不新增产品行为或通用状态机。

风格分析器仅处理默认激活的 C# 分支和语法，不加载 Unity 程序集。OX026/OX030 仅识别直接 RuntimeSystem 子类；OX025/OX028 为保守候选。OX024 依据 DispatchEvent 方法名，若业务另有同名非应用事件 API，需人工确认并改善识别，不能静默降级整个规则。架构检查可分析源码符号，但不能保证动态/反射完整覆盖。历史文件不会因新规则自动被修复；本次应单独列出工具测试结果和 miniwow 复查结果。

## 回调排版自动门禁（2026-12-04）

用户再次指出空行/换行反复遗漏。块回调大括号独占新行、控制执行体换行、独立块回调调用前后空行，现由 CodeVerify OX032/033/034 报 error；不再声称只能人工检查。规则细节以 development-rules 的空行与逻辑分组为准，回归 tests/layout_rules.py。代码交付前使用当前规则版本，不能沿用旧二进制的零错误结果。

## 2026-12-04 登录过度防御纠正

LoginSystem 不持有 requestTimeout/pendingRequestId/deadline，不实现计时 Update 和回复关联过滤；协议 requestId 只在构造消息时填写。不得凭旧测试或假设的异常情况恢复或转移这些状态。实施规则见 development-rules 的“禁止擅自增加业务防御状态”，人工核对源码及直接登录流程。此条覆盖此前允许保留登录超时/关联的分析结论。

## 2026-12-04 客户端 RPC 接收返回值

业务 RpcServerCallClient 方法统一使用 bool，接受/完成当前同步处理返回 true，拒绝/忽略/失败返回 false。派发忽略结果，不自动回复服务器或中断广播。发送接口及服务端固定签名保持各自契约。规则与人工验收项见 rpc-protocol/SKILL.md 的“客户端 RPC 接收返回值”。

## 2026-12-04 World 目录与基类

rpg3x 删除 IPlayWorld，仅保留 PlayWorld : XActionStateMachine。Systems/World 放共享世界基类，World/Home 放 Home 世界实现，新增世界按名称建子目录；HomeSystem/HomeEntity 留在 Systems/Home。移动 Unity 脚本须保留 GUID。详见 rpg3x-migration/references/battle-render.md 最新组合入口约定。

## 2026-12-04：删除重复生命周期状态

Master 不得再维护 homeRequested、homeCreated、closing、failed 等 Home 生命周期镜像，也不得换成枚举或转移到其他类。按事件直接调用 dispatcher 装卸配置系统，由系统和世界自身负责资源生命周期。Home 加载失败记录错误并返回可重试的 Login，不在 Master 缓存失败标记等待关闭。

注册/注销允许重复时，不另加 responseRegistered；一次性 Home 回复在 Update 消费时注销协议，避免在 RPC 遍历中修改订阅。PlayWorld 是否启动使用已有 state，不另加 started。当前本地流程不额外建立请求 ID 跟踪；未来远端需求以实际通信契约单独设计。

此修正覆盖先前 systems-style 审查中把 Master 四个字段判为必需状态的结论。审查应先检查框架已有职责，不以旧测试证明多余状态合理。输入历史、资源所有权和真实异步释放阶段需按实际用途区分，不机械删除所有 bool。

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
