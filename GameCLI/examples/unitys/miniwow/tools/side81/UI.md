# MW-081 支线入口与引导

2026-12-30，开发核对。本文区分原始数据、产品实现和已采集的开发证据。独立验收及最终候选的结论另记。

## 原作与现有工程

原始方法、表、组件、控制器与六条路径详见[源码复核](source/README.md)。可在产品根运行 `python tools/side81/source/verify.py`。上游在 `research/code-study/managed/decompiled/HotUpdate/Zombie`，产品代码在 `client/Assets/Scripts/Systems`。

|原作依据|本批实现|
|---|---|
|TaskProxy 更新列表时新任务头插，原任务保留位置。UIMainView.RefreshSideTaskCom 先选第一条状态 1，再选第一条状态 0|TaskCollectionEntity.GetTrackedSideTask 返回独立列表的当前对象。UIHome.InvalidateOpening 在处理主线为空之前更新支线，主线终止时仍可独立显示。无目标则撤下入口并清空奖励图片绑定。|
|UIMainView.OnClickSideTaskBtn 对状态 0 调 GotoTaskGuide，状态 1 请求单条 Scene 领奖|UIHomeSideTask 通过 ReqHomeShortcut 传当前 ID 和显示状态。HomeSystem.OnHomeShortcut 重读支线，身份和状态都匹配才发送 TaskGuideRequested 或 TaskClaimRequested。与章节领取、开场救援和首招按钮分流。|
|TaskProxy.Tips、TaskReceiveRequest 和 BuildingGameMode.ReceiveChapterTaskRewards|TaskSystem.OnSideTaskUpdated 使用已有 UITaskFinish。TaskClaimed 成功后由 HomeSystem.OnTaskClaimed 调 HomeRewardView.PlayTaskRewards，每项最多六个掉落，0.8 秒后显示首条文字，间隔 0.83 秒。只观察领取成功。|
|六行的 GuideConversationID 和 NPCTalkID 均为 0，ShowTips 均为 true。MainPage 只有一个支线按钮，没有独立支线红点绑定|沿用任务完成卷轴、状态底图、奖励框、绿色数值、手指及场景掉落。不增加支线菜单、切换键、自动对话或额外红点。商队、宠物、专精书保留源路径，等待对应业务接入。|

参考工程 development 的 UIHome.Bind 将子组件数据和点击绑定在 Widget 生命周期内。目标框架 UIWidget.Ref(VM) 按 Metadata 顺序建立 Property，Bind 失败会撤销绑定。UIWidget.Send(IUIRequest) 同步交接意图。UIHome 在 Bind 时绑定独立 UIHomeSideTask，Unref 时先释放子组件。SyncImage 通过 ImageBinding 持有奖励图，清空或解绑时释放，旧异步请求按请求身份归还。新增入口不重建 VMHome 的既有字段顺序。源码漂移检查返回 stale，本批没有刷新基线。

## 入口与原生资源

原始 MainPage 720×1560，TaskCom 和 SideTaskCom 分别在左上坐标 (0,1259)、(0,1170)，均以左下关联。既有 MiniwowPrebattleSetup.InstallTaskBar 将主线顶边定在底部上方 390，较源图直接换算低 61.5 设计像素。支线同挂 SafeArea/CampVisible，按原始相邻间距 89×1.5 放置，顶边 523.5。点击矩形为 x=87…597、y=412.5…505.5，坐标原点为安全区左下。没有移动原主线。

原生制作入口为 [author.ps1](author.ps1) 和 [MiniwowPageGuideTargetsSetup.Side](../../client/Assets/Editor/MiniwowPageGuideTargetsSetup.Side.cs)。由正式操作者在停止 Play 后发起预演、应用。通过 PrefabUtility 隔离编辑，WidgetMetadataPrefabGenerator.GenerateAt 定点预演、生成四项绑定。Main 的 hub_title_3 至 hub_title_7、Common 的 common_button_13 从 extracted-resources/fairygui 同名资源逐字节复制。奖励用 TaskRewardDisplayConfig 第一项 IconPath，数量来自任务表，避免把当前共同奖励写死。

原作描述 20 号字，进度文本跟随描述右缘。产品沿用主线 TEXT_OPENING_TASK 和单行富文本，默认 30 设计像素，长文可缩至 24。进度与描述共用黑色描边，原作进度描边为 #2D2113。产品数量框按原中心扩宽，保留原始颜色和中心。上述为实现差异，不能据此宣称逐像素一致。

原作 MainPage 先绘制 Joystick，再绘制两个任务栏。原 UIJoystickCom.OnTouchBegin 可移动底座，现工程沿用[已确认固定摇杆规则](../player/fixed-joystick-review.md)。原始摇杆轴心与支线右端几何上重叠。开发首轮发现 PlayerInputCanvas 排序 50 会将摇杆压在进度字上。仅调整 UIActorJoystick 的 Stick 绘制层级，保持固定轴心与场景输入捕获规则。复验时需观察主城空闲、拖动、其他页面开关及安全区，确认任务文字在上且摇杆可见。

## 状态光效

核查本机 client/Library/GameCLI/Continuous/cache106 的 e_ui_zhixianrenwu_weiwancheng_1 和 e_ui_zhixianrenwu_wancheng_1 原始 bundle、共用 effects_materials 与 effects_textures。按 UnityPy 读取的 Transform、InitialModule、EmissionModule、ColorModule、SizeModule、CustomDataModule 和渲染器引用核对。两包共十个粒子系统，其中两个 Effect 根渲染器禁用。UIUtils.ShowUIEffect 使用 1 / unitsPerPixel。按主线同一舞台换算，每单位 156 个源像素。

|原材质后缀|原纹理与运动|
|---|---|
|01、02|saoguang_02、mask_22、glow_12。未完成扫光周期 2 秒，有效寿命 1 秒，光晕按 0.319 和 0.491 分段。|
|03、04|mask_03、mask_21 和 ef_tex_strike_04。上下两条光边沿用不同 UV 初相。粒子每秒 5 个，寿命 0.65 秒。|
|05、06、07|quan_10、noise_08、mask_23、ef_tex_mask_14、mask_22。完成环从 0.88 放大至 1，流光横移速度 -0.8，扫光旋转 102°。|

产品用 [SideTaskLight](../../client/Assets/Data/Widgets/Home/TaskBar/SideTaskLight.shader) 将可见层合成到两个互斥的非射线 RawImage，随状态开关。材质和十张原图归 Home/TaskBar，预制持有。与原粒子系统的差异包括共用 Shader 时间、插值近似和确定性粒子采样。仍需实际构建、运行和动态审查。开发中首次 Shader 编译遇到保留字，随后预演暴露 Unity 缺组件的假空对象判断，原始失败记录保留。

## 三条已接入的页面映射

- **藏品**。Main/Tabs/1 → 府邸藏品入口 → Wait(0.9) → UIRelicDraw 的 RelicDrawCom/Stage/tenExploreBtn。现有产品将目录与探索拆为 UIRelicAlbum 和 UIRelicDraw，十连只绑定小写开头的实际按钮。保留探索页单抽及结算页再抽的不同语义。
- **强化**。Main/Tabs/0 → UIHero 已选英雄页签 → Deployed 列表索引 1 → EquipmentClick → OpenStrength → ConfirmStrength。现有路径见 [MW-076](../task-dialogue-guide-foundation/PAGE-TARGETS.md) 和[英雄页](../hero-system/UI.md)。Home 已直接打开英雄列表。DeployHeroPage/PageBottomTab/pageList/1 指向同一个已选 HeroMainPage/pageList/1 按钮，复用原生点击确认。UIHero.RefreshRoster 在空上阵位和排序后计算索引，UIHeroCard 绑定、解绑时切换目标。保留原始拼写 stengthBtn。1028007 的成功边指向缺失 1028008，失败边为 0。TaskGuideRunner.Tick 发现缺行时结束，不创建替代节点。未找到目标不自动改选其他英雄，不触发强化。
- **商店**。FunctionBtns/0 → UIMarketShop 默认金币页第一行 BuyClick → UIShopPurchase.ConfirmClick。UIMarketShop 按实际 GetOffers 返回顺序标识第一格，另一个页签保留原有免费号角引导。交易仍由 ShopEntity.Select 和购买确认处理，序号不参与业务计数。

三条均沿用 TaskGuideTarget 首射线检查、RevealRow、TaskFingerAction 和 TaskGuideMask。弱引导初始 0.2 秒输入遮罩，目标缺失按现有 0.1 秒间隔最多重查十次。关闭页面、任务完成及切换引导时撤下指示，点击本身不增加任务进度。

## 开发期首轮原片

以下均相对 client/Library/GameCLI/Side81，早于最终光效与摇杆调整，不作为最终动态验收结论。

- 212743-7fe4743c 的布局原片覆盖 1920、2160、2340、2400 和安全区切换。抽查第 39、100、176、245 帧，金币商店文字和 300 数量可读，摇杆叠压右端。
- 212838-52f770da 的点击日志在 Unity 帧 4261、4314、4367、4420 分别命中 SideTaskClick、OpenClick、BuyClick 和 ConfirmClick。212806-2cdf6961 的取消和 212825-070e72bf 的另一页签购买分开保留。
- 212955-49697a2b 的 capture/video-timestamps.tsv 对应第 133 帧 5.542678 秒府邸手指，161 帧 6.708779 秒藏品手指，204 帧 8.514359 秒探索十次手指，302 帧 12.584742 秒剧情，393 帧 16.382827 秒十项结果。Unity 帧 8705 顶页 UIRelicDraw，射线和处理者均为 tenExploreBtn，坐标 (774,525)。领取、重登及最终候选证据须另核。
