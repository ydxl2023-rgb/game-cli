# World 与战斗渲染分离

用户要求：IWorld作为世界抽象，HomeWorld封装Battle并产生帧，Oathx.Battle.Render消费命令、执行渲染与动画。取代之前HomeWorld MonoBehaviour同时管理全部逻辑与表现的结构。

实现：

- Battle/IWorld：Start、Update(f64固定步长)、Dispose、deltaTime/currentTick、frameProduced事件。不依赖Unity或Render。
- Home/HomeWorld：纯C#实现IWorld，持有IFightRuntime与PathfinderService。处理AIMaster输入、定点直移/分区路径、Input替换、位置和移动状态；通过帧事件通知订阅者。首次Start输出tick0及出生位置帧，后续每逻辑步一帧，Dispose最后输出Despawn。
- Home/HomeSceneHost：保留原场景组件GUID及prefab/网格/摇杆序列化字段；负责加载HeroEntity、配置/资源、Unity设备输入转换、累积固定步调度、连接世界与Renderer、相机/摇杆和销毁。它不再读写Animator或角色Transform位置。
- Render程序集及命名空间为oathx.battle.render / Oathx.Battle.Render。XFightRenderer校验fightId/tick连续性，消费Spawn/Move/Despawn/Pose/Locomotion/PlayAnimation。ActorShape实现IActorShape，统一持有Unity模型和Animator，完成首帧定位、XYZ插值、720度/秒转向、连续speed参数与显式动画播放。
- FightFrame构造复制命令数组；世界逻辑不引用或直接调用Renderer，通过主线程同步事件串行传递不可变批次。显示每帧调用Renderer.Update(deltaTime,alpha)，逻辑按配置固定步推进。

旧工程来源：D:/Works/rpg3x/master/v0/programmer/code/Scripts/Game/Fight/XUnitShape.lua，SHA256=58DB29CED836B15DA9BA414B1CAEBCBDF86E6A57B2CA46C23B91B28EADED8DE4。
SetPosition/SetEulerAngles/Play/EnableAnimator/IsAnimatorState映射到IActorShape；UpdateAgent里持续设置speed的思想映射Locomotion命令，禁止每移动帧Play重启动画。旧NavMesh、目标查找、伤害/状态业务不复制到Shape。旧附件、溶解、音效、血条和技能特效尚未迁移，不宣称完整UnitShape移植。

沿用机制：参考development FRAMEWORK实体/Shape分离及Core成对生命周期；沿用目标MasterSystem事件与HomeSystem叠加场景装卸，HeroStore本地存储、现有固定步和PathfinderService，不新增启动配置体系。源码漂移检查559项current。

验证：独立.NET 28项通过，Unity实际登录/移动/动画/相机/切换输入/退出重进及远距离导航PASS ALL。证据在runs/20261204-world-render。临时探针最终移出Assets。

边界：当前Home仍为一个本地受控角色；自动AI移动、完整Hero属性/技能映射、战斗伤害、网络帧同步与Player打包不在此重构完成范围。动画只消费表现命令，不反向决定战斗结果。事件是同步交付，不是异步消息队列或回滚系统。

渲染专项通过：首帧XYZ直接定位、后续XYZ插值、转向限速、显式Idle动画命令、乱序帧拒绝。最终编译完成且Console错误0，代码error0/架构问题0；编辑器预制制作查找保留OX015人工review，非运行时UI查找。
