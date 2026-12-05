# Oathx Behavior

Unity 2022.3 的简单定点行为树。Runtime 无 Unity 引用，依赖 `com.oathx.maths` 和定点版 `com.oathx.expression`；Editor 提供节点连线与实例观察。此包不包含伤害、技能或角色导航业务。

## 打开编辑器

Unity 菜单 **Window → Oathx → Behavior Tree**。

1. `Open JSON` 打开包内 `Samples~/sequence.behavior.json`，或 `New` 新建。
2. `Add node` 添加节点，拖动 Parent/Children 端口连线。选择节点编辑参数或设置根节点。
3. 子节点列表从上到下决定执行顺序/优先级，使用 Up 调整；位置不影响优先级。
4. `Document / Blackboard` 编辑整体树数据及黑板；Vector 参数在 JSON 中明确填写三个轴。
5. `Auto layout` 按层级布局，`Validate` 定位错误，`Save` 校验并原子保存。若 AI 在外部修改了文件，编辑器拒绝覆盖，需重新打开。

单体与群体通过 `domain` 区分，共用执行器。业务节点需要先在窗口的 `catalog` 注册与运行时相同的 schema。

## 对外入口

操作入口 `BehaviorService`；执行句柄 `IBehaviorTree`。`TryImport` 和 `TryCreate` 失败时返回可定位的诊断列表，不用异常控制正常的配置错误流程。

```csharp
var service = new BehaviorService();
if (!service.TryImport(json, out var definition, out var diagnostics))
{
    // Report diagnostics: code, nodeId, parameterPath, message.
    return;
}
if (!service.TryCreate(definition, binding, out var tree, out diagnostics))
{
    return;
}

tree.Update(deltaTime); // Oathx.Battle.Maths.f64
```

只有 Wait/组合节点的树可以传入 null binding。业务 Action/Condition 必须先 `RegisterLeaf(BehaviorLeafDescriptor)`，再由 `IBehaviorBinding.CreateAction/CreateCondition` 创建实例专属处理器。descriptor 声明 type、kind、允许的 domain、参数名/类型/是否必填；`GetLeafCatalog()` 返回独立副本供 AI 和编辑器读取。

动作接口：`Enter()`、`Update(f64)`、`Exit(BehaviorExitReason)`。条件接口：`Evaluate()`。创建处理器时只绑定所需主体和黑板，不需要每帧传递 Runtime 或 context。工厂只创建对象，不应在工厂阶段申请需要 Exit 释放的资源；这些操作放在 Enter 中。工厂必须为每个节点和实例创建独立处理器。

## 执行规则

- Sequence/Selector 记住 Running 子节点；ReactiveSelector 每帧重新检查分支守卫并中断低优先分支。
- ReactiveSelector 除最后一个可选兜底外，各分支必须为以 Condition 开头、至少两个子节点的 Sequence。
- Wait 在进入时读取 duration（固定字面量或黑板键），运行期间不重新采样；计时全部使用 Q32.32。
- 每次 Update 每个活动叶节点最多接收一次完整 deltaTime；不向后继传递剩余时间。零时间不执行，负时间拒绝。
- 完成/失败后状态保持。调用 Reset 才重启；Stop 幂等中止；两者均保留黑板值。
- 动作每次 Enter 对应一次 Exit，包括抢占、停止和异常。执行/清理异常变成 Error 并记录节点信息；不要把它当成正常 Failure 自动重试。
- 没有随机、并行、循环节点、热替换或递归子树。节点上限 1024，深度上限 64。宿主串行调用，不支持多个线程同时更新同一实例。

## Battle 接入

rpg3x 的 `BehaviorAIAgent` 已实现现有 IAIAgent。用正确 Actor 的 binding 创建 tree 后，赋值 `actor.aiAgent = new BehaviorAIAgent(actor, tree)`；Runtime → Actor.Update → Agent.Update 保持现有调用链，Actor 不持有 Runtime。

Agent 完成一轮后在下一帧 Reset 并重启；Error 保持到显式 Reset。停用 Agent 会 Stop，Actor 更换 Agent、Runtime 移除角色或销毁战斗会清理旧 AI。

群体由宿主先按 groupId 更新群体树，再按 actorId 更新单体树。群体发布带 revision 的命令，单体消费；成员退出时宿主撤销命令并停止相应树。独立验收已覆盖两个群体、多个成员及撤销。**正式 Battle 的群体管理、编队槽位分配和 Pathfinder 移动动作尚未接入**，不把库的群体绑定测试当作游戏战斗完成。

## 人类观察

编辑器程序集可通过 `window.Observe("Actor 10", tree)` 注册实例，选 `Observe instance` 观察；传 null 解除。需打开相同 treeId/domain 的 JSON。快照只在观察时生成，不为所有角色逐帧生成调试数据。节点显示 Running/Success/Failure/Aborted/Error，顶部显示黑板及异常。

## AI 作者契约

- JSON 是唯一逻辑资产来源；不需要操作 Unity UI 才能生成行为树。
- 格式见 [JSON Schema](Documentation~/behavior.schema.json)。schemaVersion 固定 1。
- JSON 枚举使用稳定数字：domain Actor=0、Group=1；kind Sequence=0、Selector=1、ReactiveSelector=2、Condition=3、Action=4、Wait=5、Inverter=6、ExpressionCondition=7、ExpressionAction=8；value kind Boolean=0、Integer=1、Fixed=2、Vector=3。C# 端使用枚举名称。
- 固定数值用十进制字符串，禁止 float/double 中转；`ParseFixed` 向零截断，`FormatFixed` 保证所有 raw 位往返一致。Vector 的 value/y/z 分别表示 x/y/z。
- 参数恰好提供 literal 或 key 其中之一。黑板 key 必须预声明且类型匹配。
- 节点 id 稳定且唯一；children 数组顺序是语义。坐标 x/y 仅用于编辑器布局。
- 先读取 GetNodeCatalog/GetLeafCatalog，再生成 JSON，再 TryImport/Validate；错误修复后重试。未知业务类型会拒绝执行，不会自动映射到任意 C# 类。
- 发布配置前调用 Validate；Export 支持草稿序列化，本身不是执行许可。

## 验证

包内 `Tests~/RuntimeTests` 是开发专项测试；rpg3x `runs/20261203-behavior/acceptance` 是独立外部程序集验收。Unity 编辑器操作与 Actor 接入证据位于同一 runs 目录。未做 Player/IL2CPP 构建和跨平台确定性验收。


## 表达式配置

追加节点 ExpressionCondition=7、ExpressionAction=8，节点字段 expression 为表达式源码，resultKey 为可选输出黑板键。示例见 Samples~/expression.behavior.json。

ExpressionCondition 使用 Evaluate 模式，仅允许 Query，结果必须 Boolean。ExpressionAction 使用 Execute 模式，可调用显式注册 Command；Boolean 返回值决定 Success/Failure，Void 或数值返回 Success。配置 resultKey 时，结果必须匹配声明类型；Integer 输出必须为精确整数，Vector 尚不支持。无输出键的数值结果被丢弃。表达式动作是同步一次性操作，不替代需要 Running/Exit 的移动和施法动作。

宿主实现 IBehaviorExpressionBinding.CreateExpressionEngine 返回绑定当前主体的独立引擎；每棵树创建一次引擎，每个表达式节点使用独立 context。创建时 Compile + Inspect，未知变量、方法、参数类型和查询调用命令会拒绝创建；运行前同步黑板标量，执行阶段不重新解析。没有宿主绑定时只可使用内置纯函数和黑板变量。

Editor 通过 ConfigureExpressionBinding 配置校验绑定，也可订阅 BehaviorEditorWindow.configuring 在窗口启用时装配。Validate 仅构造和编译，不执行 Query/Command；方法目录显示已注册名称、权限与结果类型。业务工厂必须在创建时不产生游戏副作用。

完整接入与 Battle 方法目录见 [表达式说明](Documentation~/expressions.md)。
