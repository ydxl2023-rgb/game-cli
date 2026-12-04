# 合并 Runtime 与逻辑世界

状态：self-tested。目标：rpg3x，2026-12-04。

用户确认取消 IFightRuntime，由 ILogicWorld 统一承载生命周期和角色管理。保留纯 C#、定点推进及逻辑/渲染隔离。

## 结构

HomeSystem → HomeWorld → HomeLogicWorld : LogicWorld : ILogicWorld。
HomeWorld 另持有 HomeRenderWorld，双方仅通过 FightFrame 命令批次衔接。

LogicWorld 合并旧 XFightRuntime 的角色注册、关系维护、输入队列、稳定更新顺序、帧号和 Spawn/Move/Despawn 输出。生命周期统一 Startup / Update(f64 deltaTime) / Shutdown，Run / Pause 控制 Ready 与运行阶段。没有内部 Runtime 实例或兼容转发层。

工厂入口为 RegisterActorFactory / UnregisterActorFactory / AddActor / DestroyActor / FindActor / TryFindActor。重复工厂或角色 ID 明确失败，有存活角色的工厂不能注销。世界负责解除 Input 与关系，工厂负责角色额外资源释放，避免双重清理。

HomeLogicWorld 注册 MasterActorFactory 并创建 MasterActor；Battle 中的 MasterActor 不依赖 HeroEntity、Unity 或模型，仍可 SetInput 切换手动/AI。Home 只接收转换后的配置、定点速度与导航数据。暂未迁移完整英雄属性、技能和装备效果。

初始帧 tick 0 直接包含 Spawn 与初始 Pose，Startup 不再为了摆放角色额外推进一次 Actor.Update。后续帧连续递增。关闭发布最终移除命令，渲染卸载完成后 HomeWorld 才通知上层关闭。

## 参考

沿用本项目 XFightRuntime 的输入校验、稳定 ID 顺序、关系刷新和帧协议；按用户新约定将这些机制迁入 LogicWorld。旧 Lua XFightLogic 初始化/玩法状态继续由 PlayWorld 协调，本次没有改写技能/伤害等玩法。development 源码漂移检查 current / 559 files；使用现有配置加载和 RuntimeSystem 应用更新入口（应用 RuntimeSystem 与已删除的战斗 Runtime 是不同概念）。

## 验收

证据目录：runs/20261204-logic-world-merge。

- 独立纯 .NET 测试 69 项断言通过：角色/工厂、关系更新、输入顺序与缺帧、异常清理、回调重入、手动零寻路、固定步与确定性重放。
- Unity 实际登录 Home、MasterActor 类型确认、加载前/加载中取消、缺失表现失败清理、Over 暂停恢复、摇杆/原动画/转向、输入替换、退出重进及外围导航全部 PASS。
- 全量 Assets/Scripts 手写代码检查零 error，保留 4 个原有 review（GamePlugin 条件编译分支及 CommonText/StorageKey/LoginEntity 判空）；架构检查零 issue。语法检查不等于完整语义证明。
- AssetDatabase 保留 GUID 将 IFightSystem.cs 中的帧协议移至 FightFrame.cs，删除 IFightRuntime、XFightRuntime、XFightSystem。产品 Assets/Scripts 和本地包中无旧类型引用。临时迁移和验收脚本已归档移除。

普通 Update 在没有输入队列时仍推进 Actor；若已有未来帧但当前帧缺失，则等待补齐，保留帧顺序约束。Home 自己在 OnUpdate 提交当前导航位移。Shutdown 尝试清理所有角色，即使某个 Input 或工厂释放抛错也继续清理，并汇总异常。

未验证 Player 打包、手机或服务端；技能/伤害/完整英雄属性转换不属于此次结构合并。
