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
