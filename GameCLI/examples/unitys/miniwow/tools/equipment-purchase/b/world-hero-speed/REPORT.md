# 原世界英雄实际速度与Spine倍率：最小补丁

2026-12-07，B隔离准备。正式文件未写、未操作Unity。本目录BASE-HASHES是本次5文件基线/修改与patch哈希，SOURCE-HASHES列实际原作及目标API；fresh development漂移结果保存在development-drift.txt，stale且未刷新基线。

## 查到的实际机制

原 `BuildingHero.cs` 声明baseMoveSpeed=3.2f；MoveTo（620）对正moveSpeedTimes设本动作倍率，>=1.5播放run且Animator.Speed=times/1.5，否则walk并直接times。实际移动（841）用3.2*times*delta；MoveFinish（854）idle并把动画/动作倍率恢复1。目标旧Actor默认英雄速度4，因此仅传3.5时实际14，既不是原11.2也没有原run倍率。

目标 `ActorEntity.FollowRoute` 现有两个参数，实际route clone与逻辑移动归Entity；手动movement分支和carrying都已有独立路径。目标 `XActionStateMachine.SetState` 真调用PushState/enter；原ActorShape只在phase变化时入场，故同Moving内1→3.5不能依靠EnterMoving刷新。

已读目标Spine源码：SkeletonAnimation.AnimationState返回state；AnimationState.GetCurrent(int)返回TrackEntry；TrackEntry.Animation公开可读；SetAnimation(int,string,bool)确实存在且找不到clip会抛错；AnimationState.TimeScale setter作用于实际动画时钟。补丁使用这些已存在接口，不添加Animator替代层/状态机。

## 补丁行为与依赖

- FollowRoute增加第三可选 `sourceBaseSpeed=0`。0用旧baseMoveSpeed；正数仅用于这次route速度，不修改原baseMoveSpeed。当前routeSpeedMultiplier由Entity只读暴露为真实动作倍率。
- purchase与tax显式传 `ExploreDispatchSetting.WorldHeroMoveSpeed`；Returning/Recalling同样传；Departing传0，其余旧调用保持默认。M在产品Excel源表新增WorldHeroMoveSpeed=3.2并正式导出，B不修改Excel或手写生成代码。
- 抵达、单点停止调用、Warp和Destroy恢复route倍率1；抵达/Warp/Destroy还恢复配置基准速度，避免临时override泄漏给下一条未指定source速度的旧行为。停下后实际位移为0，下一条本批source路线仍明确使用3.2。
- Shape复用原phase/carry状态，非carry实际Moving/Returning时读取routeSpeedMultiplier：>=1.5用run、TimeScale=times/1.5，否则原walkAnimation/倍率times。每帧只比较GetCurrent clip；同clip不重复SetAnimation，速度变化仍立即同步。绑定/停止/解绑后TimeScale恢复1，避免池化旧倍率。

|代表动作|真实速度|原动画倍率|
|---|---:|---:|
|柜台/购物税/Recalling3.5|3.2×3.5=11.2|run，3.5/1.5≈2.3333|
|自然Returning3|3.2×3=9.6|run，2|
|普通本批tax1|3.2|walk，1|
|抵达/Stop/Warp|0位移，route倍率1|idle，1|

## 不变范围

手动player仍走原movement分支、原配置速度及已配置run，TimeScale1；HomeOpeningRuntime的SetCarryingResource只作用真实player，原速度倍率和idle_water/run_water不改且TimeScale1。其他旧路线未传第三参数仍按原配置速度，不把全部NPC默认4改3.2。不改碰撞/导航/角色集合、存档、经济、receipt、取消代次、购装等待或Tax动作身份。未新增状态或通用速度框架。

## 检查与复验

git apply --check --ignore-space-change已通过，仅检查未合入。此patch依赖M源表导出的WorldHeroMoveSpeed，不能据检查成功冒称Unity已编译。M合入新候选后执行当前代码/架构检查与编译，R按差异读取真实Actor位移速度和Spine.TimeScale：3.5与3两组、sameMoving税动作从1升级3.5、抵达/中断/解绑重绑恢复1；同一动画trackTime应持续推进而非每帧归零。对手动跑/提水各快速观察1例确保旧动作未受影响。

本批英雄资源须实际具有run/walk/idle；Spine缺clip会明确失败，补丁不以idle静默替代run。静态源码不证明资源存在、真实帧推进或视觉播放通过。
