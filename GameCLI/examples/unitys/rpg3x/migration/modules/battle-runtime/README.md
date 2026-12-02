# 多战斗运行句柄

2026-12-02 完成本地多战斗 API 重构，状态为 self-tested。

原作 XFightManager.CreateFight 返回 XFightEntity，fights 集合管理多个战斗。该机制沿用为 IFightSystem.CreateFight 返回 IFightRuntime，XFightSystem 登记和销毁多个实例。用户要求新增的定点数和渲染分离由 oathx.battle、oathx.render 两个程序集承接。battle 无 UnityEngine 引用，具体表现由 XFightRenderer 消费 FightFrame。

## 接口与生命周期

IFightSystem.CreateFight(fightId, actorIds) 返回独立运行句柄。每个句柄拥有角色状态、完整输入帧缓冲和当前逻辑帧。不同战斗可使用相同角色 ID。运行中 fightId 唯一，创建失败不占用 ID。

创建后，将 runtime.initialFrame 交给该场的渲染器，包含按角色 ID 排序的 Spawn 指令。runtime.SubmitInputs(tick, inputs) 复制完整权威输入帧，空帧表示该 tick 无操作。runtime.TryStep(out frame) 在下一帧可用时推进一次，将输出 frame 交给同场的渲染器。currentTick 为最后成功推进的模拟帧，初始为 0。宿主可以交错调度多个 runtime，缺输入的一场独立等待。

IFightSystem.DestroyFight(runtime, out frame) 对本系统拥有的活句柄执行销毁，返回 true，并提供下一帧的 Despawn 指令。宿主继续将该帧交给对应渲染器。已销毁句柄拒绝输入，TryStep 返回 false。外部系统句柄、已销毁句柄或 ID 重用之前的旧句柄返回 false，输出为 null。校验使用实例身份，防止相同数字 ID 误删新战斗。

系统的创建和销毁由宿主串行调度。同一 runtime 的提交输入、推进和销毁也由宿主串行调度。每场渲染器分别接收本场从 0 开始的完整帧序列。重新创建的战斗使用新的句柄和渲染器。

```csharp
IFightSystem fights = new XFightSystem();
IFightRuntime first = fights.CreateFight(1, firstActorIds);
IFightRuntime second = fights.CreateFight(2, secondActorIds);

firstRenderer.Apply(first.initialFrame);
secondRenderer.Apply(second.initialFrame);

first.SubmitInputs(1, firstInputs);
second.SubmitInputs(1, secondInputs);
if (first.TryStep(out FightFrame firstFrame))
    firstRenderer.Apply(firstFrame);
if (second.TryStep(out FightFrame secondFrame))
    secondRenderer.Apply(secondFrame);

if (fights.DestroyFight(first, out FightFrame finalFrame))
    firstRenderer.Apply(finalFrame);
```

## 验证

运行证据在 runs/20261202-battle-runtime。verify.ps1 直接读取 Unity Editor 新编译的 oathx.battle.dll，验证不同战斗的相同角色 ID 状态隔离、不同帧进度、缺帧独立等待、重复 ID 和创建失败恢复、销毁隔离、外部句柄与旧句柄隔离、ID 重用，以及反序输入/反序到达/输入复制/空帧的确定性回放。

Unity 编译和 Console 错误检查通过。GameCLI 项目级代码检查与架构检查通过，静态覆盖边界保留在原始报告中。此次行为测试使用无画面运行库，场景内多场渲染和跨平台帧同步属于后续验收范围。
