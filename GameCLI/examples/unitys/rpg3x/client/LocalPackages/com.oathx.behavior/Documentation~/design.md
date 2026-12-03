# Oathx Behavior 初版设计

状态：2026-12-03 已完成 v0.1 运行库、Editor、JSON 校验与 Actor 薄接入，并注册到 manifest。本文保留设计依据；最终 API 和已验证范围以 ../README.md 为准。群体协调已通过测试绑定验证，正式 Battle 群体/导航业务仍待实现。

## 范围与依据

- 包名 com.oathx.behavior，命名空间 Oathx.Behavior。
- “单行树”暂按“单体树”理解；支持单体决策、群体协调，不实现通用可视化编程平台。
- 目标 Unity 2022.3.62f2。参考 TheKiwiCoder 的节点连线、黑板和运行高亮交互，不直接引入其整个实现。
- 现有 IActor 持有 IAIAgent，IAIAgent.Update(f64 deltaTime) 已具备时间入口。保持 Actor 不持有 IFightRuntime 的约定。
- Runtime 仅依赖 com.oathx.maths，使用现有 Oathx.Battle.Maths.f64；不复制数学类型，不引用 Unity、Battle 或 Pathfinder。
- Battle 提供动作/条件适配，Editor 引用 UnityEditor。开发遵循 GameCLI/skills/oathx/development-rules/SKILL.md。

## 数据与实例

一份不可变树定义可以创建多个运行实例。定义只有节点、参数、有序子节点和黑板声明；游标、计时、动作状态和黑板值均属于实例，不在定义中共享。

公开数据类型 BehaviorDefinition、BehaviorNodeDefinition、BehaviorValue、BehaviorDiagnostic、BehaviorSnapshot；状态 BehaviorStatus 包含 Idle、Running、Success、Failure、Aborted、Error；同一枚举用于运行句柄与观察。

黑板首版支持 bool、int、f64、F64Vector3D；角色和群体引用使用稳定 int ID。键必须声明类型，禁止任意 object、UnityEngine.Object 或跨实例共享可变对象。成员列表由 Battle 的群体适配管理，不塞入通用值系统。

## 最小公共入口（候选签名）

BehaviorService 为统一创建、校验和文档操作入口：

- GetNodeCatalog()：返回内置节点及业务注册节点的类型、描述、参数 schema 和适用域。
- Validate(BehaviorDefinition definition)：返回全部可定位诊断。
- TryCreate(BehaviorDefinition definition, IBehaviorBinding binding, out IBehaviorTree tree, out diagnostics)。
- TryImport(string json, out BehaviorDefinition definition, out diagnostics)。
- Export(BehaviorDefinition definition)：稳定输出规范 JSON。

IBehaviorTree 为实例句柄：

- Update(f64 deltaTime)：推进一次，返回 BehaviorStatus。
- Stop()：中止正在运行的动作，清除执行游标；幂等。
- Reset()：先中止动作，再重置游标和计时；默认保留黑板当前值。
- TryGetValue / TrySetValue：只允许声明过的键及匹配类型。
- GetSnapshot()：按需取得节点状态和黑板的只读快照。

终态保持到 Reset；持续 AI 由 AIAgent 在下一次逻辑帧重置再推进。禁止一帧反复重启完成的根节点。

扩展接口：

- IBehaviorBinding：实例创建时绑定主体，按 action/condition 的稳定类型 ID 创建处理器，并提供 schema。无需每帧传入 IFightContext。
- IBehaviorAction：Enter()、Update(f64 deltaTime)、Exit(BehaviorExitReason reason)。处理器每实例每节点独立，绑定主体、参数和黑板访问句柄。
- IBehaviorCondition：Evaluate()，只读判定，不产生移动等副作用。

不强制使用者实现树调度器或组合节点；内置执行器及实现类 internal。类型注册显式完成，不依赖程序集扫描、动态编译或任意 C# 执行。

## 首版节点

| 节点 | 行为 |
| --- | --- |
| Sequence | 按顺序执行；失败即失败；Running 时记住当前子节点 |
| Selector | 按顺序尝试；成功即成功；Running 时记住当前子节点 |
| ReactiveSelector | 每帧重新检查优先级；高优先分支接管时中止原低优先分支 |
| Condition | 执行业务条件，返回 Success/Failure |
| Action | 执行业务动作，可持续返回 Running |
| Wait | 使用 f64 累积时间，达到 duration 时成功 |
| Inverter | 翻转 Success/Failure，保留 Running |

ReactiveSelector 首版只接受由纯 Condition 作为守卫的 Sequence 分支，最后可有无守卫兜底。先检查守卫，再中止旧分支，最后进入新分支；失败分支当帧可继续尝试下一项，已经尝试的分支不重复执行。活动动作每帧最多推进一次。

动作成功、失败、被抢占、Stop、Reset、宿主移除时，Exit 对每次 Enter 恰好执行一次；未进入的动作不执行 Exit。动作异常转换为可定位运行错误并停止该实例，不能悄悄当成普通 Failure。

deltaTime 为零不推进，负值拒绝。一次 Update 中每个活动 Wait/Action 最多接收一次完整 deltaTime，不向后续节点传播剩余时间；叶节点在该帧首次进入也可推进一次。首版无循环、递归子树和 Parallel，验证节点数/深度上限，避免执行无限循环。

## 群体与单体

两种树共用定义与执行器，通过定义中的 domain（actor/group）和绑定能力校验区分。

- 群体树：选择共同目标、生成阵型槽位、分配成员、发布命令。不直接调用角色移动。
- 单体树：读取最新命令、移动、追击、执行动作。只有单体执行器控制该角色的持续移动操作。
- 群体命令包含 groupId、revision、targetActorId、destination 等强类型数据，由 Battle 持有；Behavior 核心不定义战斗命令。
- 群体树发布命令节点须幂等，仅命令内容变化时更新 revision。
- 固定帧先按 groupId 更新群体树，再按 actorId 更新单体树。成员变更在帧边界应用；退出群体立即撤销该群体命令，防止悬挂目标。
- 单体优先级可为：死亡/受控处理 → 有效群体命令 → 自主行为 → 等待。具体节点由 Battle 实现，初版库用无战斗依赖的测试绑定演示。

共享同一棵树定义不等于群体协同，仍需独立群体实例和命令所有权。

## 面向开发 AI 的资产格式

UTF-8 JSON 是唯一树定义来源，人类编辑器与 AI 修改同一份数据；不把节点藏在 ScriptableObject 子资产中。

- 顶层 schemaVersion、treeId、domain、rootId、blackboard、nodes。v1 JSON 枚举使用 schema 中列出的数字映射，C# 使用具名枚举。
- 节点含稳定 id、type、parameters、children；children 数组顺序即优先级，不能自动按 ID 排序。
- 业务叶节点类型 ID 稳定，例如 actor.moveTo，不用 C# 完整类名作为资产身份。
- 参数支持有类型的字面量和黑板键引用。f64 用十进制字符串输入输出，由整数算法直接解析、按确定取整规则转换；规范导出保证 raw 值往返一致。禁止经过 float/double。
- v1 坐标布局使用节点顶层 x/y 字段，仅供 Editor 使用，Runtime 决策不读取；当前未提供逻辑哈希 API。
- 校验重复 ID、缺根、断链、环、多父节点、不可达节点、子节点数量、未知类型、参数范围、黑板类型和 actor/group 能力不匹配。
- 诊断含 code、severity、nodeId、parameterPath、message；提供 JSON schema、节点目录及合法示例，供 AI 自动生成和修复。
- 初版采用整份导入→校验→原子保存，不另建复杂补丁协议。保存前比较源文件版本/哈希，避免人类编辑器覆盖 AI 外部修改。

## 可视化编辑器

使用适配 Unity 2022.3 的 UI Toolkit + GraphView，GraphView 依赖仅封装在 Editor 内。

- 从注册目录创建节点、拖动、连线、删除、编辑参数与黑板、显式调整子节点顺序。
- 支持 Undo/Redo、自动布局、保存、外部变更检测和错误节点定位。
- 导入或保存使用同一套 Runtime 验证，不允许编辑器和 AI 产生不同语义。
- Play Mode 选择实例（actorId/groupId），观察 Running/Success/Failure/Aborted、黑板及失败原因。
- 只观察被选实例，快照按需读取；不每帧为全部角色生成日志或序列化 JSON。
- 首版不做运行中热替换树，不加入嵌套子图、动画时间线和通用脚本节点。

## 目录与实施顺序

后续包目录：Runtime/、Editor/、Documentation~/、Tests/、Samples~/。目前已实现 Runtime/Editor/Tests~/Samples~，具体交付见 README。

1. Runtime：JSON 数据契约、类型目录、校验、七种节点、定点计时与中止语义。
2. Unity Editor：读写同一份 JSON、节点连线、参数、Undo/Redo 和运行观察。
3. Battle 接入：现有 IAIAgent 包装实例；群体先发布命令，单体消费命令并通过 PathfinderService 驱动移动。

验收：Wait 定点边界；相同输入一致轨迹；实例黑板和动作状态隔离；优先级抢占及清理次数；非法树诊断；JSON 精度往返；群体命令撤销和成员变更；编辑器保存前后执行一致。群体测试分别覆盖一个群体多成员、多个群体、成员移除。

性能以多个实例固定帧实测并记录耗时和分配，不提前承诺角色数量。运行热路径避免遍历字符串、解析 JSON、反射、LINQ 和全量快照。
