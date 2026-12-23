---
name: core
description: 使用或维护 com.oathx.core 的 XApp、插件、XEventModule 生命周期与事件机制，接入基于 RuntimeSystem 的业务系统。
---

# Oathx Core

必须遵守 [开发规范](../development-rules/SKILL.md)。工程定位见 [Oathx](../SKILL.md)。

## 源码入口

必须先读 [development 学习入口](../references/development/README.md)、[配置与启动](../references/development/CONFIGURATION.md) 和 [框架契约](../references/development/FRAMEWORK.md)。执行源码漂移检查；配置读取必须沿用 cfgBundle/bundleSource → 资源 → IConfigData → Excel 字段的机制，不按类型硬拼资源目录。

开发、重构或审查 GamePlugin 时，先读 [GamePlugin 参考工程分析与标准](references/game-plugin-standard.md)。学习 development 的安装职责分解，同时核对目标框架重载契约；不得把参考工程的历史直接引用或拼写视作用户最新规范的例外。

阅读包内 `Runtime/XApp.cs`、`XPlugin.cs`、`XPluginManager.cs`、`XEventModule.cs`、`XEventDispatcher.cs`；业务侧对照 `Assets/Scripts/Systems/RuntimeSystem.cs` 及目标系统的配置入口。

## 系统契约

- 支持该字段的版本通过 XAppConfigure.disableTracking 统一控制启动时的埋点策略。旧配置默认保持开启。关闭时跳过内置渠道初始化和埋点登录，管理器不注册或派发统计请求。开发环境默认值由各产品配置，禁止把项目偏好写成全框架默认值。

- 应用事件统一经 `XPluginUtility`（定义在框架 XPluginManager.cs 内）。FireEvent 同步派发、PostEvent 入队；GameUISender 的 Send/Post 分别使用这两个入口，不保留仅用于派发的 dispatcher 引用。事件入口统一不授权改变原有时序。
- 系统的初始化事务封装为带业务名的 InstallX/UninstallX，避免隐藏框架 Install/Uninstall；OnActive 订阅后直接返回 bool InstallX 的结果。只有订阅的系统不增加空安装方法。完整准则见共享开发规范。

- 当前 RuntimeSystem 继承 XEventModule。Active 先设置激活状态，再调用 OnActive；Detive 清除激活状态，再调用 OnDetive。不要绕过框架入口手动模拟状态。
- 保持 `OnActive(): bool`、`OnDetive(): void` 等继承签名。异步操作的发起与完成分开，OnActive 返回不代表资源或网络已经完成。
- 按当前系统的订阅时机配对清理；OnDetive 处理该系统页面及资源。`UnsubscribeAll` 与页面关闭之间空一行。
- 业务系统类名应与现有配置加载入口匹配；修改类型名时检查配置源表与导出数据，不能只改 C#。
- XApp 管理启动，业务系统管理自身行为，不为新页面复制应用启动或网络管理代码。
- XLauncher 是普通 UGUI 组件，XApp 使用私有序列化引用。具体要求见 [Launch](../system/launch/development/SKILL.md)，不能因 Core 存在单例基类而把 XLauncher 改为单例。

修改后编译并检查 Console；生命周期变更应验证激活、停用及重复进入时的资源和订阅行为。

## bool 事件回调（rpg3x 本地包已接入）

XEventModule.Subscribe<T> 保留 GenericCallback<T> 的 void 重载，新增 Func<T, bool> 重载并复用原注册路径。bool 表示业务操作是否接受；事件派发忽略返回值，不短路、不聚合，也不表示异步完成。业务直接用具名 On 方法订阅，不另加 void 包装。取消订阅继续使用原订阅 ID。其他产品包使用前核对是否已有该重载。

## 2026-12-07：状态回调显式 bool 结果

rpg3x 本地 Core 的 ActionStateNormal（进入/退出）、ActionStateUpdate 改为 bool，PlayWorld 及 Home 的状态回调同步改为 bool，拒绝处理用 return false，正常完成用 return true。禁止添加 void 适配层丢弃结果。UpdateMachine 返回更新结果，PlayWorld.Update 同步返回 bool；状态变更通知 ActionStateChanged 仍是 void 通知，不是可拒绝的操作回调。

进入回调 false：移除未完成的新状态，不通知其已进入；PushState/SetState 返回 false。退出先移除状态再调用清理，退出 false 表示清理结果失败，不回滚已释放资源；PopState 返回结果。ClearOrBlockState 继续清理快照中其他状态并聚合结果，空栈清理成功；SetState 在清理失败时不进入新状态。Update false 仅报告本次未处理，不隐式退出、重试或添加防御状态。回调自身可能切换状态，必须保留其实际状态结果。

验收覆盖拒绝进入、更新结果、失败退出、重入切换、关闭中的回调及实际 Home 重进；证据 runs/20261207-state-bool。此修改仅作用 rpg3x 的 LocalPackages，不自动修改 development 或其他产品。
