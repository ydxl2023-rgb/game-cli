# Rpg3x

所有关卡地图的规划、制作、替换、刷怪点标注与导出统一执行 [章节地图制作](../../../skills/oathx/rpg3x-level-map/SKILL.md)。

新增或调整任务时先执行 [任务开发工作流](../../../skills/oathx/rpg3x-tasks/SKILL.md)。优先组合已有配置，只有核实存在能力缺口后才扩展通用机制。

涉及派发、抢占或空闲补位时执行 [任务导演](../../../skills/oathx/rpg3x-director/SKILL.md)。涉及玩家表现、耗时或弱项分析时执行 [玩家统计](../../../skills/oathx/rpg3x-statistics/SKILL.md)。统计分析不得改变主线剧情。

Rpg3x development uses the [migration development Skill](../../../skills/oathx/rpg3x-migration/SKILL.md). For UI, scene and validation work, read its [historical corrections](../../../skills/oathx/rpg3x-migration/references/corrections.md). For character/combat work, also read its [Battle/Render contract](../../../skills/oathx/rpg3x-migration/references/battle-render.md). These distinguish confirmed product requirements from current implementation facts.

Before writing or refactoring C#, study [the user-authored reference style](../../../skills/oathx/references/development/AUTHOR-STYLE.md). Match its direct workflow and avoid speculative defensive layers; retain the user’s explicit formatting corrections.

Follow [GameCLI instructions](../../../AGENTS.md) and [Oathx development rules](../../../skills/oathx/development-rules/SKILL.md).

The Unity project is `client/` (Unity 2022.3.62f2). Launch and Login are the current implemented baseline. The user has now authorized product migration from the Lua DEMO at `D:/Works/rpg3x/master/v0`, preserving its UI and gameplay using C# and the current framework. The confirmed direction is a working local version first, server integration later.

For migration work, read [RPG3X migration Agent](../../../skills/oathx/rpg3x-migration/SKILL.md) and [migration status](migration/STATUS.md). Use the old DEMO as the product design/behavior reference and current standard templates as framework patterns. Work through complete feature slices; do not present the existing sample Login as migrated authentication or add unrelated demo systems. The legacy source is read-only, including its junction targets. Do not import its Lua runtime, remote code patches, signing keys or old framework wholesale.

LocalPackages are independent snapshots of development, never links to its writable packages. Keep runtime entry in Assets/Scripts/GamePlugin.cs and UI assets in Assets/Data/Widgets/. Excel configuration sources live in config/. Verify UIStudio project identity before synchronization.

Use PowerShell 7 (`pwsh.exe`). Never modify development as a side effect. Rpg3xSetup.Build and Rpg3xIntegration installation helpers can overwrite the current scene/assets; do not rerun them as ordinary validation.

Current UI orientation (user correction, 2026-12-01): **1080×1920 portrait**. This supersedes the earlier landscape login request. Keep Login prefab layout, CanvasScaler reference resolution, Game View, Player screen orientation and UIStudio design consistent. Do not rerun historical landscape preparation scripts on current assets.

World integration code lives in `client/Assets/Scripts/Systems/World/`: shared `PlayWorld.cs`, and one subdirectory per world (`Home/` initially). Do not restore IPlayWorld. HomeSystem/HomeEntity remain under Systems/Home. Preserve script GUIDs using AssetDatabase when reorganizing Unity assets.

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

## 购买模型资源工程

模型源工程为 `G:/Cq/egg/My project`（Unity 2022.3.62f2，URP）。Mini Legion Warband HP 源目录为 `G:/Cq/egg/My project/Assets/Mini Legion Warband HP`。源工程作为只读资源参考，客户端统一存放于 `client/Assets/Data/Monsters/<角色名>/`；主模型、战斗 Prefab 和覆盖控制器位于角色根目录，原动作放 `Animations/Default`，原始外观预制放 `Prefabs`。共用材质、贴图放 `Monsters/Shared/Materials` 和 `Monsters/Shared/Texture`。不再创建旧的 `Data/Monster` 目录。配置使用工程内 Assets 路径；移动资源通过 AssetDatabase 保留 GUID。角色、AI、语言和动作映射见 [Warband](migration/modules/warband/README.md)。

## 雇佣到岗（2026-12-29）

所有新雇佣角色均乘狮鹫抵达，降落前盘旋一圈。英雄落在村长附近，工人落在对应岗位，落地后才开始工作。复用 Home 的雇佣队列和 FlyTo 配置。读档不重播，保留加伦的救援剧情。见 [任务配置说明](migration/modules/task-system/director.md)。


## 本地开发任务看板

批量委托可用 [开发任务 CLI](../../../clis/task-cli/README.md) 将计划保存到本项目的 SQLite 任务库。游戏内任务仍按上方的任务开发工作流处理。通过 `.\tasks.ps1 board` 查看状态，`.\tasks.ps1 claim --plan "计划名" --agent "执行者" --json` 在指定计划内续办或领取下一项。任务进入测试中后，按验收标准实际验证，再用 `done --evidence` 记录结果。中断时记录进展或阻塞原因。只推进本次委托范围内的计划。
