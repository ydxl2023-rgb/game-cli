---
name: rpg3x-packages
description: RPG3X 项目中创建或接入本地 UPM 包，维护 asmdef、Editor/Runtime 分层与 VS 工程同步。
---

# Oathx 依赖库集成

以 `examples/unitys/rpg3x` 为产品根。先读 [工程约定](../../../examples/unitys/rpg3x/AGENTS.md)，涉及 C# 时遵守 [开发规范](../development-rules/SKILL.md)。旧 Lua 工程只读。历史记录与当前实现冲突时，按用户最新约定和实际源码核对。

## 定位

先读 [框架接入](../framework/SKILL.md)。检查 client/Packages/manifest.json、packages-lock.json 和 LocalPackages 的 package.json、程序集引用及实际解析路径。确认是产品快照，避免写到 development。

## 实施

先确定对外入口和最小依赖。纯逻辑保持 noEngineReferences，编辑器代码放 Editor 专属程序集，Unity 适配留在边界。跨包修改检查依赖方向。移动资产保留 meta 和 GUID。

## 验收

用 Unity 刷新、编译并重新生成 IDE 工程，排查包路径与 asmdef 约束，避免手改生成的 csproj。用实际消费端调用，分别报告 Editor、Player 覆盖。

按需查阅 [sql](../../../examples/unitys/rpg3x/migration/modules/sql/README.md)、[partitioned-navigation](../../../examples/unitys/rpg3x/migration/modules/partitioned-navigation/README.md)。
