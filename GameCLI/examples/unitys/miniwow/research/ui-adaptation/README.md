# 1080×1920～1080×2400：原作适配机制与 Miniwow 统一方案

2026-12-03用户补充确认了[适配开发与验收粒度](ACCEPTANCE-RULES.md)：以锚点、伸缩关系和主要位置/交互正确为准；最短与最长屏做代表性检查，中间高度快速核对几何，不逐分辨率对像素细调。下文的源码与历史研究记录保留，后续执行按该最新规则掌握复验范围。

日期：2026-12-02。目标是确定这段竖屏比例范围的统一机制。本轮为源码、原包与目标 UGUI 实现研究，没有更改 Unity 运行代码、Canvas、场景或 prefab。

**统一方案按用户最新澄清确定为：1080×1920 + CanvasScaler 按宽缩放，页面根节点随屏幕变化，UI 根据锚点和可伸缩区域布局，战斗按实际相机投影。**

1080×1920～1080×2400 是设备支持范围。保留当前 Canvas 的 1080×1920、按宽缩放；统一工作集中在根节点、锚点、背景覆盖、安全区及页面内部布局。原作 720×1560 换算得到的 1080×2340 只作为原始资源和关系的参考坐标，不要求产品切换到该画布基准。此前提出的 1080×2340 + Expand 不再作为 Miniwow 的推荐方案。

## 1. 原作已经证实的机制

### 全局入口与实际页面尺寸

原作热更新程序集的 `Zombie.UIManager.Initialize` 调用：

```csharp
GRoot.inst.SetContentScaleFactor(720, 1560);
```

本轮重新对原始 `hotupdate.dll` 提取 IL，确认确实调用二参数重载，见 [原始调用 IL](original-scaler-call.il.txt)。这不是从截图反推的数字。

`UIManager.ShowViewAwait` 对新建和重新打开的页面都执行 `SetAdaptiveCom`，随后才初始化/显示页面。`SetAdaptiveCom` 把页面放到 `(0,0)`，并设置：

```text
pageWidth  = ceil(Screen.width  / UIContentScaler.scaleFactor)
pageHeight = ceil(Screen.height / UIContentScaler.scaleFactor)
```

因此，720×1560 是设计坐标，不是强制所有页面保持该固定尺寸。`UIManager` 中另一个固定 720×1560 的 RenderTexture 用于 UI 模糊背景，不能把它当成全屏页面尺寸策略。

实际原作业务代码：

- [UIManager.Initialize](../code-study/managed/decompiled/HotUpdate/Zombie/UIManager.cs#L247)
- [ShowViewAwait](../code-study/managed/decompiled/HotUpdate/Zombie/UIManager.cs#L315)
- [SetAdaptiveCom](../code-study/managed/decompiled/HotUpdate/Zombie/UIManager.cs#L681)

### 缩放算法：注意 FGUI 与 UGUI 的同名枚举不同

原包的 FairyGUI 原生方法体尚未完整恢复，因此二参数重载内部不能冒称已逐指令审阅。对应公开框架的固定提交 `798fc47e4349be37cd16763ee9c356e61212f0dc` 提供下列辅助依据：

- [GRoot 二参数重载](GRoot.public-798fc47e.cs.txt#L74) 转发到 `MatchWidthOrHeight`。
- 已留存的该提交 `UIContentScaler.ApplyChange` 在该模式使用 `min(width/designWidth, height/designHeight)`，属于等比完整显示。
- 当前项目安装的 UGUI 1.0.0 `CanvasScaler.HandleScaleWithScreenSize` 中，**Expand** 使用这个 min 公式。
- UGUI 的 **MatchWidthOrHeight** 使用对数插值；`match=0` 是固定宽度，`match=.5` 是几何平均，均不能仅凭枚举同名认定为原作同一算法。

公开框架是辅助实现依据，不能消除原包可能存在定制的边界。min 公式解释原作对应公开框架的缩放机制；Miniwow 按最新需求保留固定宽度缩放，这是明确的产品差异。沿用原作的动态根节点、布局关系和战斗投影机制，不机械复制其全局缩放选择。

公开源码来源：

- https://github.com/fairygui/FairyGUI-unity/blob/798fc47e4349be37cd16763ee9c356e61212f0dc/Assets/Scripts/UI/GRoot.cs
- https://github.com/fairygui/FairyGUI-unity/blob/798fc47e4349be37cd16763ee9c356e61212f0dc/Assets/Scripts/UI/UIContentScaler.cs
- https://github.com/fairygui/FairyGUI-unity/blob/798fc47e4349be37cd16763ee9c356e61212f0dc/Assets/Scripts/UI/FieldTypes.cs

### 内部控件按关系变化，没有统一压扁整个页面

本轮核对 `level`、`building`、`groupbattle` 三个实际原包的 SHA256，均与已有解码记录一致。原始包定义的根设计尺寸为 720×1560。下表直接来自解码的 relations，数字类型以公开 RelationType 定义交叉核对。

| 页面/元素 | 原始关系 | 对应行为 |
| --- | --- | --- |
| GatherHeroPage / n51 面板 | Width、Bottom_Bottom | 宽度随父节点，下沿固定，面板内部保持比例 |
| GatherHeroPage / team0～2 | Center_Center、Bottom_Bottom | 三列相对中央排列，整体跟随底部 |
| GatherHeroPage / btnEnter | Center_Center、Bottom_Bottom | 出战键在底部中央 |
| GatherHeroPage / btnBack | Left_Left、Bottom_Bottom | 返回键在左下角 |
| ExploreMapPage / MapTitle 等 | 顶部与居中关系 | 标题随顶部，地图不是整屏非等比拉伸 |
| ExploreMapPage / CloseBtn | Left_Left、Bottom_Bottom | 原作地图返回键在左下角 |
| ExploreMapPage / DispatchList、TaskCom | Bottom_Bottom 等 | 底部信息随根节点高度变化 |
| GroupBattleOverviewPage / Team0～2、Rewards、ReturnBtn2 | Center_Center、Middle_Middle | 三列卡片、奖励和返回操作以页面中心为共同参考 |
| LoadingPage / 背景 | Width、Height | 背景跟随页面尺寸；图片铺放方式另看 Loader 设置 |

`UIExploreMapView` 创建地图元素时还使用 `(page.width - 720) / 2 + data.x` 补偿横向扩展，进一步说明原作会在部分屏幕上获得比 720 更宽的逻辑页面。

迁移时必须保留原组件间关系。Width/Height 关系表示相对目标尺寸的变化，不等于把所有子图片、字体和角色一起拉伸；`percent=false` 的绝对关系也不能擅自换成百分比布局。

### 战斗：先适配相机，再计算三路 UI

原作 `GroupBattleGameMode.OnLoadFirstResource` 先 `AdaptCamera`，之后才打开 `GroupBattleMainPage`。实际相机为正交相机，原场景初始半高 10.5。

`AdaptCamera` 在屏幕比 720/1560 更窄时增加正交半高：

```text
cameraHalfHeight = 10.5 × max(1, (720/1560) / (screenWidth/screenHeight))
```

`UIGroupBattleMainView.OnShow → Adapt` 把每一路的世界顶边和底边通过 `UIUtils.GetUIPos` 投影到页面，计算其 y 与 height，然后填充上、下背景。三路世界中心为 `5.36, 0, -5.36`，每路世界高 5.1。

| 实际屏幕 | 相机半高 | 单路像素高 | 三路中心距屏幕顶部 |
| --- | ---: | ---: | --- |
| 1080×1920 | 10.5000 | 466.2857 | 469.9429 / 960 / 1450.0571 |
| 1080×2160 | 10.5000 | 524.5714 | 528.6857 / 1080 / 1631.3143 |
| 1080×2340 | 10.5000 | 568.2857 | 572.7429 / 1170 / 1767.2571 |
| 1080×2400 | 10.7692 | 568.2857 | 602.7429 / 1200 / 1797.2571 |

这解释了之前的问题：`602.7429 / 1200 / 1797.2571` 是 **2400 高屏幕的计算结果**，不能固定用于 1920 高屏幕。

依据：

- [相机适配](../code-study/managed/decompiled/HotUpdate/Dungeon/GroupBattleGameMode.cs#L108)
- [三路投影 Adapt](../code-study/managed/decompiled/HotUpdate/Dungeon/UIGroupBattleMainView.cs#L217)
- [世界转 UI](../code-study/managed/decompiled/HotUpdate/Zombie/UIUtils.cs#L242)
- 已有原始场景相机证据：`tools/first-battle/fidelity/presentation-source/scene-camera.json`。

## 2. Miniwow 统一方案

### 全局画布与安全区

统一保留以下原生配置：

```text
Scale Mode           = Scale With Screen Size
Reference Resolution = 1080 × 1920
Screen Match Mode    = Match Width Or Height
Match                = 0 (Width)
```

继续使用 Unity 原生 CanvasScaler、RectTransform 与布局组件，以及现有 Oathx Widget、VM、Metadata。原作机制用于指导页面关系，不引入 FairyGUI 或另一套全局缩放系统。

```text
scale = screenWidth / 1080
logicalViewport = (1080, screenHeight / scale)
```

| 设备像素尺寸 | 等比缩放 | UGUI 逻辑视口（浮点理论值） | 多出来的空间 |
| --- | ---: | --- | --- |
| 1080×1920 | 1 | 1080×1920 | 最短支持高度，页面内容须在此高度正常布局 |
| 1080×2160 | 1 | 1080×2160 | 纵向扩展 240 |
| 1080×2340 | 1 | 1080×2340 | 纵向扩展 420 |
| 1080×2400 | 1 | 1080×2400 | 纵向扩展 480 |

宽高比相同的 720×1280、900×1600 等设备遵循相同的逻辑布局。900×1600 的逻辑视口为 1080×1920，900×2000 为 1080×2400。

相同物理宽度下，字体、图标和按钮的尺寸保持一致，高度差由锚点、可伸缩区域及间距吸收。在无安全区差异时，从 1920 增至 2400：贴顶元素的屏幕顶部距离不变，贴底元素整体向下移动 480，居中元素向下移动 240。列表可用高度随之增加。页面在 1920 高时就应排得下，不能靠把一整张固定 2400 高页面缩小来通过。

采用以下结构职责，并通过现有页面制作工具绑定：

| 区域 | 规则 |
| --- | --- |
| 全屏 Widget 根 | 始终 Stretch，offset 为 0，实际宽高由 Canvas 决定 |
| 背景/遮罩 | 根矩形随实际视口全屏覆盖，不固定 2400 高；有美术比例的图片按比例铺满和裁切，九宫格面板仅拉伸可拉伸区域 |
| 关键操作和信息 | 使用实际 `Screen.safeArea` 的归一化锚点；上下边距只应用一次 |
| 中部内容组 | 保持字体、图标和按钮比例，中心锚定；纵向空间通过内容区高度和间距调节，最短高度下核对可读性与操作范围 |
| 列表 | 实际视口随屏幕变化，单元格保持尺寸；超出内容走原 ScrollRect/Fancy 列表 |
| 动画 | 布局放在外层容器，动画作用于内层；不以每帧旧坐标覆盖自适应结果 |

原作热更新业务代码中未查到直接使用 `Screen.safeArea`；不据此推断整个原作平台层没有安全区逻辑。Android 安全区属于本产品必须补齐的明确平台差异。

### 页面按原作关系迁移

- **Home、登录、加载、通用弹窗**：统一 Canvas 入口与安全区规则，保留各自原始布局依据。弹窗面板居中，背景铺满，列表区域伸缩，不按名称批量覆盖原有布局。
- **地图**：地图内容、顶部信息、底部功能分开；动态内容使用真实逻辑视口。地图返回键最终按原作左下关系落实到安全区。当前临时放到左上的返回修正不能称为原作等价布局。
- **集结**：宽度跟随屏幕、面板和操作贴底，三列相对中央排列。替换当前固定 2400 高父容器与 `bottomInset` 补偿，继续保留原入场动画、队伍与出战判定。
- **结算**：插画、三列卡片、奖励、返回操作共用同一参考坐标，保留原中心关系与完整显示。不再同时使用固定居中 2400 高资产、额外页面缩放和独立按钮比例定位。
- **战斗**：使用上面的原作相机规则和投影顺序；每路 Surface、渐变边缘、Boss HUD、预警及路终结果共用一条实际矩形，角色血条和数字投影到该矩形。

Miniwow 当前用三个房间相机与 RenderTexture，原作使用共享战场相机。保留 Miniwow 的资源生命周期，但要按原作相机可见世界宽度计算房间相机 aspect、纹理尺寸与 Surface 比例；不能只改 RawImage 的高，把 1080×570 纹理拉伸到所有屏幕。上、下背景按实际三路边界补齐，操作按原关系定位。

## 3. 实施顺序与验收口径

1. 冻结当前已实测的 APK、真实存档与页面截图，记录现有 UI 引用、动画、VM、Metadata；保持原资源 GUID。
2. 核对并统一创建/重建 Canvas 的制作入口和场景配置，保持 1080×1920、Match=0。页面根、背景、安全区共用约定，固定 2400 高不能代替全屏根。
3. 按原 FGUI relations 逐页迁移制作数据及现有资产，保留原始美术和动态绑定。创建/修改资产走既有 UnityCLI / Unity 原生资产工具，先 dry-run 后应用。
4. 按原作世界坐标与相机投影替换当前战斗固定矩形。移除被新布局替代的地图、集结、战斗和结算局部补偿，保留业务、动画与退出清理。
5. 在 1080×1920、1080×2160、1080×2340、1080×2400 四个比例以及有/无安全区下验收。检查重开页面与屏幕尺寸变化后的重排。
6. 每个比例都核对登录、Home、地图、集结、三路战斗/Boss、胜负结算、回城；同时检查显示范围、文字/角色比例、按钮可点击区域、血条归属及动画结束状态。

检查场景与运行态创建的 Canvas 数量和配置，不能只检查 App.unity。静态代码/架构检查、Editor 编译、APK 构建和 MuMu 全流程分别记录，不以数学表格代替设备运行。

`6af006f7` 是上一轮 900×1600 MuMu 的局部修复。2026-12-02 已在工作区落实本方案：32 个正式预制纳入审查，18 个需要修改，其余沿用原有局部布局；全屏资产按实际画布伸展，地图、集结、战斗和结算的旧局部补偿已替换。已完成四档高度及模拟安全区的 Editor 布局检查，详见[实施与验证记录](../../tools/ui-adaptation/README.md)。真实 Play Mode 只验证到登录/开场及分辨率切换；这不等于战斗通关或 Android 验收。

## 4. 可复核证据

[study.py](study.py) 只读原资料，验证三个原 UI 包的哈希、抽取已有解码的布局关系、记录关键源码哈希，并计算四个比例的投影结果。它还与已有 720×1600 原作相机推导结果交叉比对，避免把新假设写成已知原作值。

运行：`python examples/unitys/miniwow/research/ui-adaptation/study.py`。本轮执行通过，输出 [evidence.json](evidence.json)。

证据边界：拥有原作 HotUpdate 业务代码、原 UI 包和场景数据；公开 FairyGUI 实现只作辅助，原生引擎方法体不完整。本轮没有运行原作在这四个比例的实时对照；Miniwow 的实施和 Editor 证据单独记录，不据此宣称原作全流程或 Android 已通过。
