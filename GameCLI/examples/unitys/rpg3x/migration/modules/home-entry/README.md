# Login → Home 与原作相机

日期：2026-12-01。范围：现有竖屏登录页点击登录后进入本地 Home；沿用已导入的实模布局，匹配“小骑士冲冲冲”的相机。不是在线认证，也不代表 M1 本地档案或 M2 战斗闭环完成。

## 来源与实现

- `miniwow/tools/main-scene/scene.json`：原 Unity 主相机、旋转层级、视野与裁剪面。
- `miniwow/research/code-study/managed/decompiled/HotUpdate/Zombie/CameraController.cs`、`Utility.cs`、`BuildingPlayer.cs`：CameraToFocus、145.9 初始距离、玩家初始位置和三单位焦点提升。
- development 的 Master 系统与项目现有 Login/Entity/Widget：事件编排与生命周期范式；读取实际 rpg3x 的旧版 Dispatcher API，装卸操作延迟到事件遍历结束。
- 原始导航、205 个模型、挂点、占地、尺寸均不变。本次仅修改相机与运行入口。

`propFunctionSystem.xlsx` 新增常驻 Master 和按需 Home；`propScene.xlsx` 定义 SCENE_HOME；CommonText 新增加载与失败提示。通过 UnityCLI Excel 修改源表，并由本项目 e2cs 导出生成代码和运行数据。

LoginEntity 管理服务器可用性、进入锁、提示和最近进入的本地区服。UILogin 仅展示并发出原有按钮意图；加载中禁用按钮与选区。LoginSystem 发出 LocalHomeEntryRequested；Master 通过配置 ID 装卸系统；HomeSystem 加载完成、确认相机可用后发出 HomeReady，再关闭 Login/Launch。没有伪造账号、令牌或在线认证成功。

Home 使用 Additive 保留 App/UI。当前 XRes 只提供 Single 场景加载且需要资源索引，因此本切片在 HomeSystem 内使用 Unity SceneManager 的 Additive API；没有改框架包或另外创建全局资源层。Unity 加载不可取消，停用后等待操作结束再卸载自己的场景；清理完成前不接受重复进入。入口相机和 AudioListener 随交接停用，返回后恢复。

相机为透视：pitch=35°、yaw=-135°、FOV=25°、near/far=0.3/200、HDR=false。145.9 是原作焦点投影算法的距离，不是直接对新场景焦点做 145.9 单位后退；先按原始高度投影，再补偿导入时 Y=-35 的平移。最终初始相机位置约 `(22.05250,48.68480,60.07250)`，焦点对应出生点上方。缩放范围100–180，地面拖动半径45是本地浏览约束。支持鼠标拖动/滚轮、单指拖动/双指缩放，UI 起始触点不交给场景。

## 复现与验证

1. 打开 `client`，从 App 进入 Play Mode（配置工具同时设置 App 为编辑器运行入口）。
2. 选择非维护区服，点击现有“登录”：Home 就绪后登录页与 Launch 隐藏。
3. 鼠标左键拖动地面、滚轮缩放；角度固定，不旋转世界模型。
4. 开发验证可通过 UnityCLI 调用 `Rpg3xHomeVerification.Run`，从 Login 状态执行整组用例。此 Editor 工具把实际 Button 指针事件交给原有 VM/UI 绑定，不绕过登录按钮直调 Home。

证据：`runs/20261201-home-entry/runtime-verification.json`。维护服阻止进入、20次连击只加载一次、仅一个主相机和监听器、缩放/拖动范围及重置、返回、无效路径失败后重试、创建前取消、加载中取消、重新进入均通过。取消时 `operationExists=true`、`operationDone=false`，随后 Home 被卸载且 Login 解锁。`home-portrait.png` 为实际相机1080×1920渲染，无临时整图缩放。

故障注入曾尝试在 Play Mode 修改 Build Settings，产生不可靠的缓存/持久化状态，故弃用此测试方式。最终工具只临时修改内存中的场景路径并在 finally 恢复；App/Home 构建条目已重新保存，最终验证通过。早期验收工具超时属于测试工具调试，不应作为最终产品运行证据。

运行源码静态检查：0 error、4 review，架构0问题。review 包括 GamePlugin 的非激活 Player 条件分支，以及已有 CommonText/StorageKey/LoginEntity 的空参数契约；这些保持显式失败/拒绝处理。生成的 Config 与 VM 代码不手工修改。独立验收结果见同目录 `independent-acceptance.json`。

## 边界

- 仍使用已有 Editor Local 配置加载；Player 配置/Bundle 打包尚未实现和验收。本切片不能作为正式发布版本。
- 未增加主角、移动导航、交互建筑、战斗或服务器。未改变已知模型造型与导航重叠限制。
- 缩放/拖动数学边界已验证，手机触摸硬件手势尚未实机验证。
- 返回登录是内部事件接口，没有添加原登录 UI 中不存在的按钮。
- `Rpg3xHomeSetup.Configure` 仅配置相机和入口，不重建世界；显式模型重建工具现在复用同一相机配置，避免回退到正交总览。
