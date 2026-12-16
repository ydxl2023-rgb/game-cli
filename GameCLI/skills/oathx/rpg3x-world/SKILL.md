---
name: rpg3x-world
description: RPG3X 项目中维护 PlayWorld、VirtualWorld、DisplayWorld、HomeWorld 的装配、状态机和逻辑帧渲染。
---

# 世界与帧通信

以 `examples/unitys/rpg3x` 为产品根。先读 [工程约定](../../../examples/unitys/rpg3x/AGENTS.md)，涉及 C# 时遵守 [开发规范](../development-rules/SKILL.md)。旧 Lua 工程只读。历史记录与当前实现冲突时，按用户最新约定和实际源码核对。

## 定位

以 Systems/World/PlayWorld.cs、Systems/World/Home、Systems/Fight/Battle/VirtualWorld.cs 和 Scripts/World/DisplayWorld.cs 为准。历史文档中的 IPlayWorld、IFightRuntime、HomeService、独立 Render 库已被取代。

## 实施

HomeSystem 持有 HomeWorld。三个基类使用 XActionStateMachine 与虚方法，Startup 接收 WorldConfigure，Update 推进，Shutdown 清理。逻辑按 f64 固定步产生 RenderCommand，显示侧负责资源、插值、动画与场景关闭。PlayWorld 等待两侧就绪再推进。

## 验收

检查首次加载、暂停恢复、加载失败、关闭重入与重登。验证指令顺序、无丢帧重复消费、释放晚到资源，无 Unity 类型流入 Battle。

按需查阅 [world-layout](../../../examples/unitys/rpg3x/migration/modules/world-layout/README.md)、[world-render](../../../examples/unitys/rpg3x/migration/modules/world-render/README.md)、[logic-world-merge](../../../examples/unitys/rpg3x/migration/modules/logic-world-merge/README.md)。
