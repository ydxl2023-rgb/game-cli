# 实施依据

- development 源码漂移检查：559 文件 current，2026-12-03，无变化。
- 已读 development 的 `com.oathx.core/Runtime/Machine/AIState.cs`：生命周期进入/更新/离开模式可以参考，但其依赖 Unity、持有状态机，并采用 `OnUpdate(float deltaTime)`；不是可直接复用的纯定点行为树执行器。
- 已读 rpg3x 的 `IAIAgent`、`IActor`、`XActor.Update`、`XFightRuntime.RemoveActor/Destroy`：沿用 Actor 持有 Agent、仅传递 f64 deltaTime 的时间契约；新库不得反向引用 Battle。
- 已读 `com.oathx.maths` 的 f64 定义与 asmdef：复用 Q32.32 Raw 与既有数学程序集，不复制新的 Fix 类型。
- 已读 `com.oathx.pathfinder/Editor/PathfinderWindow.cs` 及 asmdef：沿用独立 EditorWindow、Editor-only 程序集与 Unity 原生编辑器资源机制。
- TheKiwiCoder 仅为交互参考；本次没有复制第三方实现代码。编辑器面向项目实际 Unity 2022.3，而非直接安装要求较新 Unity 的上游包。
- 新建 JSON 只承载行为树结构与节点参数，不替代产品 Excel 中的角色、技能、数值或文案配置。业务能力通过显式注册和绑定提供。
