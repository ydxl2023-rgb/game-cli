# Battle / Render 开发接入契约

阅读基线：2026-12-02。用户新增了两个库并要求先阅读；以下区分当前源码事实与后续开发建议，不把未实施能力写成完成项。接入前重新检查源码变化。

源码位于目标 `client/Assets/Scripts/Systems/Fight/Battle` 和 `Render`。这是用户新增的库布局，不因通用系统目录规范擅自搬动。

## 当前事实

- `oathx.battle.asmdef` 禁止 UnityEngine 引用。XFightSystem 管理多个独立 IFightRuntime；它是库对象，不是业务 RuntimeSystem，不应直接填入 FunctionSystem 启动表。
- 创建后 initialFrame 为 tick0 的 Spawn；SubmitInputs 接收完整输入帧，复制并按 actorId 排序；拒绝未知/重复角色和已提供或已模拟的 tick。缺失下一帧时 TryStep 返回 false。
- 当前“完整”是调用方提交契约，不要求每个角色都有输入；未列出的角色不移动，空输入列表也可以推进 tick。
- 当前输入仅为 XZ 位移，所有角色初始坐标为零；没有属性、技能、伤害、AI、碰撞、胜负或奖励规则。
- 当前 Runtime 使用 Q16.16 的 Fix，溢出抛异常，乘除向零截断。Maths/fp 已加入 FixPointCS 的 f32/f64、向量、四元数；这些类型尚未替换当前 Fix。更换前明确精度、溢出、负值舍入与转换语义并做对照，不只批量改名。
- FightFrame 输出 Spawn/Move/Despawn。Render 依赖 Battle，单个 XFightRenderer 绑定一个 fightId、场景 root 和共用 prefab；要求从0开始连续 Apply，不接受跳帧或其他战斗帧。
- 渲染把定点转成 float 后赋 localPosition，保留 prefab 的 Y。没有插值、独立角色资源映射、动画特效或通用 Dispose；宿主负责完整应用最终 Despawn 或清理所拥有的视图。
- 创建、输入、推进、销毁由宿主串行调度；Render 的 Unity 对象操作在主线程。当前代码不等于已实现网络帧同步、回滚或跨平台确定性证明。

## 后续角色与战斗迁移

先从旧 Lua 和配置提取“输入、条件、状态变化、结果、展示”的行为映射，再按现有库边界扩展：战斗数值与规则进入 Battle，模型/动画/特效进入 Render，应用系统负责配置、场景、输入与生命周期的编排，UI 发意图。

新增机制先定义输入与输出契约，避免逻辑读取 Transform、Animator、Time.deltaTime 或用渲染回调决定伤害结果。定点并不自动保证确定性：随机种子、实体遍历、目标选择、取整和时间推进仍需明确并验证。

优先实现用户指定的最小完整切片，不预建无调用者的庞大框架。扩展后按实际变更验证：同输入序列复现、多实例隔离、缺帧等待、非法输入、销毁后行为、数值边界，以及视图同步与清理。第三方数学库依赖以 `Maths/fp/IMPORT.md`、许可及上游版本记录为准。
