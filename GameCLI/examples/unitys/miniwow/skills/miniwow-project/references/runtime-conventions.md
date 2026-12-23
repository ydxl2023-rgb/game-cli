# Miniwow 当前运行时约定

2026-12-05序列化兼容补充：FightReport.Capture及村庄存档通过Newtonsoft JSON复制/恢复，FightAction只读字段的构造参数名属于现有JSON契约。为遵循命名规范改参数时，须用目标版本支持的JsonProperty明确保持原键，并对真实旧战报、整档和Capture执行往返回归；仅token或直接构造等价不能证明该契约保持。具体故障及修复见[第三章实施依据](../../../tools/chapter-three/MECHANISMS.md)。

涉及新页面、Fancy列表或Widget集成时，先参考[UI生成与集成经验](ui-integration-lessons.md)：尽早验证真实入口、单项交互和关闭重开，集中检查schema、创建顺序及绑定注册，再扩充并按差异复验。已完成页面继续增量推进，不因本经验重做整页。

2026-11-25 整理。这里记录当前产品决定，旧 IMPLEMENTATION/研究记录仍可追溯，但不能作为恢复旧架构的依据。

## 入口链路

开发阶段默认关闭埋点。现有 `Assets/Resources/XAppConfigure.asset` 和新建配置使用 `disableTracking = true`，启动时生效。该选项控制埋点登录、事件和广告统计，不影响游戏登录、版本检查或广告业务。发布前按产品需要明确选择，构建时不自动开启。

Launch → GamePlugin 读取配置 → 按 FunctionSystem 的 InstallOnStartup 安装 Master 与 Login。Home 不标启动安装。Master 常驻是产品职责；InstallOnStartup 本身不是常驻标志。

Login 发 LoginSucceed，Master 按配置 ID 激活 Home，保留 Login。HomeSystem.OnActive 订阅事件后 `return InstallHome()`；InstallHome 持有 OpenHome 协程，协程创建 HomeRuntime 并等 Load 结束。场景、Home 配置、Actor 初始化及 UIHome 初始化完成后发送 HomeReady；Master 再卸载 Login。异步安装返回 true 不代表 IsReady。

OnDetive 取消订阅后调用 UninstallHome，取消初始化协程、关闭所属 Widget（使用局部 widgets 数组）、请求 RuntimeManager 销毁 HomeRuntime。失败回到保留的 Login，不能假装已进入游戏。Master 监听 LoginSucceed、HomeReady、ReturnToLogin、SystemActive、SystemDetive，不访问 Home 的内部 VM 或角色。

## 高频业务查询

2026-12-22 用户确认。此规则强制适用于 Miniwow 全部系统，包括逐帧更新、定时轮询、事件回调、逐角色或逐条目循环和界面刷新。

1. 高频业务判断只读所需字段。按单个对象判断存在性、状态或数值时，优先复用权威数据持有者的只读方法。缺少接口时由持有者提供最小查询，保留无记录、已完成等状态的原有区别。禁止向调用者暴露可变存档、集合或事务候选。
2. 禁止先复制完整集合再查一个对象，包括在辅助方法中间接调用 Capture、整表克隆、ToArray、ToList 或 ToDictionary 后再筛选。审查实际调用链，方法改名不能消除复制。例：旅店判断某英雄是否仍有未完成的住院记录，可按 heroId 调用 TryGetHospitalVisitTiming，查询成功且阶段不为 Complete 才符合条件。
3. 仅当调用方确需独立数据副本时才允许 Capture，例如界面需要脱离可变状态的展示数据、战报需要冻结历史输入，或同步回调可能改变正在遍历的集合。明确副本用途、所需范围和有效期，只复制必要内容。保留原有业务顺序、同帧事件可见性、事务隔离与失败回滚。

4. 高频业务查询必须避免闭包及不必要的临时对象分配。检查捕获局部变量的谓词、委托、装箱、迭代器和中间集合。例如按英雄判断交易预约时，避免每次构造捕获 heroId 的 Any 谓词。小集合可按原顺序直接遍历，命中即返回。
5. 对大集合的高频重复查询，优先评估由权威数据持有者维护运行时索引。结合数据规模、查询频率、变更频率和维护成本选择方案。相关业务状态未变化时，禁止为此类查询反复重建索引或全量扫描。
6. 运行时索引必须能从权威状态恢复。加载或重置时同步初始化，相关变更在原有生效时点更新，确保同帧后续读取可见。失败或回滚后不得残留候选状态。一个对象可关联多条记录时，必须保留原有多条记录语义，移除其中一条不得误清其他记录。

## 静态配置业务索引

2026-12-22 用户确认。以下规则强制适用于 Miniwow 全部系统。

1. 静态配置的业务索引统一由 Game 层对应业务模块建立和维护。优先复用现有主键查询，按业务需要增加分组、排序及组合索引。禁止将这些业务规则写入 Oathx 配置框架、通用导表工具或生成的 Config.Excel 代码。
2. 配置加载成功后初始化，或在首次使用时按需建立。同一版本配置内只读复用，禁止在高频查询中反复全表扫描、筛选、排序或构造临时集合。配置重载成功时切换到对应的新索引，失败时不得混用不同版本的数据。配置释放时清理相应引用。
3. 仅索引由静态配置决定的数据。建筑等级、库存、动态价格及其他可变条件按当前业务状态读取。不得向调用方暴露可改写共享结果的集合或可变业务对象。
4. 例如建筑模块按 LevelID 分组并按 Order 保持原有稳定顺序，医院和旅店按当前等级查询。升级后立即切换分组，无须重建全部配置索引。保留同序记录、缺失配置和异常校验的原有语义。

## 事件订阅生命周期

2026-12-23 用户确认。适用于 Miniwow 全部事件，不限触发频率。

1. 由订阅者按系统或对象生命周期配对订阅和退订。系统沿用 OnActive 与 OnDetive，页面或复用对象按实际绑定和解绑时机管理。重复激活不得重复订阅，释放后不得残留监听。
2. 回调中禁止新增、移除或清空正在派发的事件监听。嵌套派发时同样保护尚未返回的外层派发。一次性业务以业务状态判断是否已处理，在可能同步重入前设置状态，并保留失败回滚语义。
3. 沿关页、销毁、解绑和系统卸载路径核查间接变更。若操作会修改正在遍历的监听集合，回调只记录处理意图，待相关派发全部返回后再由生命周期入口执行。保留正常清理，不得跳过退订或统一延迟所有事件。

## 高频事件分发

2026-12-22 用户确认。以下规则强制适用于 Miniwow 全部高频事件驱动系统。

1. 按事件类型和有效状态组织订阅或索引，只向可能受影响的对象分发。禁止为筛选少量候选而在每次通知时遍历全部业务对象或复制完整集合。索引用于缩小范围，保留权威业务条件判断。
2. 任务进度按条件类型索引活跃任务。有指定任务 ID 时同时约束身份，无指定 ID 时覆盖该条件的全部活跃任务。保留原匹配、进度更新和完成规则，不得漏掉同一条件下的多个任务。
3. 由持有者在激活、完成、失效、章节切换及加载恢复等状态变化时维护索引，重置或退出时清理。保持原有生效时点，回滚后索引与权威状态一致。不得每次通知重建索引。
4. 保持原有处理顺序、同步重入时的可见范围、存档与事件发布顺序。回调可能增删候选时，采用稳定遍历或仅保留必要的候选快照，防止漏发、重发及奖励重复领取。

## 高频数值查询

2026-12-22 用户确认。以下规则强制适用于 Miniwow 全部系统。

1. 高频数值查询只计算目标值及其必要依赖。禁止为了读取单个数值而构造完整业务对象、展示快照或无关集合。确需完整展示时再组装展示数据。
2. 单值、完整展示和预览路径必须复用同一套权威计算规则。保留各自输入状态、加成顺序、取整、边界和溢出语义，禁止复制公式后分别维护。
3. 同一次业务处理中，同一对象、相同输入且依赖状态未变时复用计算结果。例如一次恢复英雄状态时只求一次最大生命值，供当前生命值和百分比换算使用。
4. 优先使用局部结果。状态发生变化后必须重新求值，同帧写入、事务候选、回滚、预览与已提交状态均须正确区分。跨帧缓存须明确全部依赖及失效机制。

## 资源分层和依赖检查

2026-12-22 用户确认。所有系统开发、审查与验收均须执行。

1. 公共字体、图标、材质和无业务依赖的公共组件按用途分层。公共包禁止直接或间接引用业务包。业务专属资源和预制体归属对应业务包。抽取共享组件时由业务侧传入专属资源，检查嵌套预制体、序列化字段及覆盖值。
2. 禁止自环、双向引用和多包循环。使用 Oathx 构建工具检查 Unity 清单中的直接依赖。发现循环必须阻止发布，按报告的环路定位真实资产引用，禁止删除清单依赖、跳过检查或放宽卸载条件掩盖问题。
3. 保存构建输出根目录的 `bundle-dependencies.csv`。逐包审查 direct、indirect、fileBytes、closureBytes 和 cycle。closureBytes 包含自身和去重后的全部依赖文件大小，不代表实测内存。公共包到业务包的单向违规由项目按资源归属单独核查。

## 资源所有权

2026-12-22 用户确认。以下规则适用于 Miniwow 所有系统，覆盖冷加载、缓存命中、并发请求、页面复用、切场、回登录与系统退出。

1. 每份有效持有都要明确所有者、取得时机和归还点。按取得时相同的规范化地址及资源类型或框架返回的对应句柄归还，禁止仅凭对象名猜测资源身份。共享资源按真实持有者独立管理，合并底层加载时保留每个消费者的归属。
2. 预热由明确的缓存所有者负责。同一缓存生命周期内重复预热已有资源不得重复增加持有。常驻公共资源须明确常驻范围和最终释放时机。缓存失效或加载失败后允许按需重试。
3. 页面或页面缓存负责 Prefab 的持有和归还。区分实例销毁、页面隐藏、缓存淘汰和资源归还。Sprite、Texture 等随实际绑定取得，替换、解绑或列表项复用时归还原绑定。同一所有者重复设置同一有效资源不得重复取得。
4. 异步加载失败、取消、重绑、页面关闭及迟到回调均须清理本次请求的持有。不得重复归还、覆盖新绑定或影响其他消费者。引用归零后按缓存策略和 Bundle 依赖安全回收，禁止通过强制清零、清空全局缓存或强制 GC 掩盖失衡。

**本次框架修复授权。** 对 UI 引用失衡，先沿 Miniwow 调用方、Oathx Widget 和 Bundle 核对实际取得、归还及依赖链。确认公共机制缺陷后，用户已授权直接修复 Oathx 框架源码并同步对应维护源。先核对包来源、版本和同步方向，保留两端差异及回归证据，避免仅改生成缓存或以各页补丁代替公共修复。授权不改变既有 Git 提交、推送和发布限制。

## 预加载幂等性

2026-12-22 用户确认，所有系统强制执行。Oathx 统一管理预热，业务只声明资源集合、时机与有效范围。

1. 同一缓存生命周期内，同一规范化地址和兼容类型最多有一份预热持有。并发请求合并，重复命中已预热资源时新增加载和新增引用均为零。真实绑定独立计数，释放一个绑定不能影响其他持有者。
2. 加载失败、取消或资源失效后允许重试。缓存清理时归还预热持有，旧请求不得污染新生命周期。禁止用页面静态标志永久跳过预热。
3. 配置和输入未变时避免每次打开页面重新遍历、拼接和去重资源表。保留原预热时机和显示行为，验证快速翻页、返回重开及冷启动无缺图、闪图或错图。
4. 公共机制由 Oathx 维护。用户指定的框架维护源为 GameCLI 下的 `examples/unitys/development/client/LocalPackages`。与 Miniwow 同名包逐项比较，只移植当次框架修复，禁止整包覆盖。记录包版本、源路径、差异及回归结果。只修改项目副本时必须标注同步未完成。

## 所有权

|类型|职责|不能承担|
|---|---|---|
|GamePlugin|配置和基础设施装配，系统加载/卸载|具体 Home/战斗业务阶段|
|MasterSystem|常驻事件协调、按配置系统ID调度|缓存 LoginSystem/HomeSystem 实例、平行 MasterPhase 状态机|
|HomeSystem : RuntimeSystem|入口事件、页面、场景生命周期编排|VM 字段修改、角色数据规则|
|HomeEntity|Home 配置快照、入口规则、Actor 集合和逻辑推进|场景对象/表现引用|
|ActorEntity|单角色数据、位置及行动规则|Spine/Transform/UI|
|ActorShape : XActionStateMachine|每个角色独立表现状态机|重置实体、权威结算|
|HomeRuntime : GameRuntime|Load/Ready/Unload/Stopped 中管理场景资源|成为 FunctionSystem 玩法模块|
|GameRuntime : XActionStateMachine|公共状态机钩子及推进|预建无需求战斗逻辑|
|RuntimeManager : XSimpleSingleton|按类型创建、查询、释放 Runtime|替代业务 System、永久保留退出场景|
|HomeScene/HomeNavigation|序列化场景引用、输入/导航适配|复制实体规则或跨系统访问|

CreateRuntime 复用活动实例；DestroyRuntime 先移出活动注册，再 Shutdown，待 IsStopped 后销毁组件。DontDestroyOnLoad 保障异步清理，不表示返回登录后继续运行。GamePlugin 关闭清理剩余 Runtime。FightRuntime 已继承 GameRuntime，负责战场与播放生命周期，结算和回城按[集结战斗约定](group-battle.md)核对。

扩展 Runtime 时，重写 InitStateMachine 必须先调用基类注册公共状态，再注册业务状态。启动失败、加载中取消及正常退出最终都必须到达 Stopped，否则管理器会永久等待销毁。加载和清理所需场景路径在启动时从配置取得并由 Runtime 持有，不依赖退出时配置表仍可用；验收必须包含失败启动和加载中退出。

HomeEntity 合并原 TownEntity 的角色集合，ClearActors 只释放角色，不重置 HomeSnapshot。HomeScene、HomeNavigation 放 Home/Scene；HomeSceneCamera、HomePopupFit放Home/Common；跨功能安全区/箭头组件为Scripts/Common下ViewportSafeArea、OperationArrowRenderer。迁移保留 GUID；导航资源的历史 Town 目录不等于还存在 TownSystem。

## 配置、路由和事件

- Scene/Actor/FunctionSystem/公共文案使用产品源表和生成 ID；资源与配置无证据不得硬编码兜底。
- Home.xlsx 的目的地在读取边界经 StringEnumConverter 转成 HomeEntryRoute，实体和 HomeEntryRequested 全程枚举。Settings/Task/Chat 为 HomeShortcut。None 不是合法配置目的地。
- 固定反馈来自 propCommonText.xlsx → e2cs → LanguageConfig → CommonText.Get。propLanguage.xlsx 是当前导表链生成物；有翻译时先解决保留/合并，不能直接覆盖。
- UIHome 是原 MainPage 的产品预制，位于 Assets/Data/Widgets/Home/UIHome.prefab。配置目的地存在或发出了事件不表示目标业务已实现，未接入仍显示语言表提示。
- 应用事件只通过 XPluginUtility。FireEvent 立即派发，PostEvent 入队。GameUISender 与 Loader 同文件但独立类；不直接继承到 GamePlugin，不缓存 dispatcher。
- HomeReady 当前采用 FireEvent；历史提出 PostEvent 后已按时序选择纠正。任何改变排队策略都需检查返回/卸载时的行为。

## 已废止方案

TownSystem、TownEntity、IGameRuntime、MasterPhase、SystemCompositionRequested、LocalGamePrepared、SessionGameplayChanged 不属于当前架构。不能因历史文档或旧截图重新引入。没有独立业务数据时不创建 MasterEntity 来维护会话阶段。

不增加 requestedActive/ready/generation 来重复框架已有状态。Home 通过 Coroutine 句柄取消、UISystem 取消加载及 Runtime 状态释放；具体不可取消回调的问题需单独说明，不将代次计数器当标准模板。

## 输入与尚未完成范围

角色使用原作资源与恢复导航；摇杆固定位置，按下检查 UI 阻挡，已捕获手势跨其他 UI 继续移动，松手归中。暂停、失焦、页面关闭释放输入。Spine 表现已接入的范围见 tools/town 与 tools/player；不代表完整原作 AI、战斗或建筑经济。

BuildingEntity 作为建筑集合的设计已确认；建筑解锁、升级、交互经济与战斗循环仍须独立实现和验收。资源用途索引、数据库 annotation、原始路径和哈希继续维护；已提取不等于已导入或已可玩。

## 验证入口

- tools/login/verify-session.ps1：登录交接、失败重试、返回与取消。
- tools/home-ui/verify-uihome.ps1：入口、地图往返、锁定/未接入反馈；脚本末尾快速重启需再查最终状态。
- tools/town/verify-runtime.ps1：Runtime 注册与失败释放。
- tools/player/verify-player.ps1、tools/town/verify-town.ps1：输入、角色及场景行为。
- GameCLI verify code + verify architecture：配合编译；不能用以前的通过记录替代本次验证。

这些是复现入口，不表示本次文档整理重新执行了全部 Unity 运行验收。


## Home职责整理（2026-12-08）

Hero/Building目录只归类已有身份/集合与建筑规则，不新增System或存档。HospitalEntity拥有现有制作/治疗规则，RecruitEntity.Rewards拥有首次授予和任务激活/转片规则；村庄仍以同一Snapshot/Commit保存库存、个人钱包、deadline和收据。

Opening目录持有HomeOpening与专属UI/VM，Home保留既有场景/动作完成编排，HomeEntity.OpeningStorageKey解析原home.homeentity.opening，未另建OpeningSystem。所有TaskClaimed/HomeRewardsGranted的世界奖励改由UIHome序列化HomeRewardView持有，独立于开场Widget和剧情状态；设施遮挡与关闭清理保持。

TaxSystem（配置10012）随Home会话安装，HomeReady恢复观察，HomeSessionClosing关闭页面；普通税页关闭仍接收真实HomeHeroTaxArrived。HomeTaxRuntime继续实际走税点与0.5秒到达等待。Home向TaxOpenRequested转交原guide；Tax只在实际页面就绪后回复HomeFacilityOpened。TaxEntity规则修改同一村庄候选，不另存税金或钱包。

VillageTaskObservations位于Task，负责原村庄任务观察/首招自动领奖衔接；HomeVillageRuntime只推进世界路线。UIHomeBuildingEntries替代旧医院限定名，仍投影医院、旅店、商店、铁匠和税所。详细证据见tools/home-structure的本轮交付，历史统计/报告保留其当时名称。
