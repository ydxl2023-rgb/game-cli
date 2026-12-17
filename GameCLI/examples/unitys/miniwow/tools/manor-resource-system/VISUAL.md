# 领地视觉制作与缺口

2026-12-16。此记录属于开发证据，运行时、媒体与独立签收见整体验收台账。

## 原件与复现

- 原包目录为产品下 `client/Library/GameCLI/Continuous/cache106`。使用本机快照，未连接游戏服务器。Manor 的 `assets_data_ui_atlas_manor_9afe270b46b464af1c07148c41d714ed.bundle` SHA-256 为 `6d783baa767739684ef8e5dfe9848b800bb2b021cd771b7ec7b5099ea65875b8`，Lord 的 `assets_data_ui_atlas_lord_6d062d7be1e2b2846fe8762da7d6c8fd.bundle` 为 `8d73fb50aaf0c143b57f7d7b37e024a68033162cc7dd925fab93fdd30dfe5f1f`。Main 等已解包输入来自 `extracted-resources/assets/data/ui/atlas`。
- 在产品根运行 `python tools/manor-resource-system/ui/decode.py`，复用 `first-battle/fidelity/exact/decode_ui.py`、`fairy_catalog`、`opening.audit_original_ui` 与上批雕像的实例覆盖读取方法。UnityPy 1.25.3 实际读取 106 个组件、309 张图片输入、6 条路径、21 个原表工人的骨骼数据并核到每个原二进制包含 walk_f。组件映射、路径、原图集与模型哈希见 [source.json](ui/source.json)，其引用的解包 PNG、skel、atlas 在本机忽略目录 `ui/cache`。未将模型解析数量计为安装或跑通数量。
- `python tools/manor-resource-system/ui/labels.py --apply` 通过已有离线 UnityCLI Excel 提供器逐项预检再写入、回读，首轮制作前计 57 行，集中修复新增文案以导出回读为准。初版与增量日志在 `ui/cache/labels` 与 `ui/cache/labels-extra`，最后一轮在后者复用 0000 记录位。既有源表由集成者统一导出。原有静态按钮标题取 FGUI 实例覆盖，运行时动态提示用 CommonText，属性标题按 tbglobal.AuraAttrs、tbattribute.AttributeType、tbtotalattribute.Name 对应。
- [制作脚本](../../client/Assets/Editor/MiniwowArenaSetup.Manor.cs) 沿用 MiniwowArenaSetup.Import、Draw、Build、Guide，先向 `client/Library/GameCLI/ManorSystem/ui.request` 写入 `dry-run`，成功后写入 `apply`。由独占操作者执行。预制采用 Unity 预览场景与 PrefabUtility，官方 WidgetMetadataPrefabGenerator.Generate 依次执行预检与正式绑定。首次生成回读 `ui-dry-run.json`、`ui-apply.json`、`UIManor-False.json`、`UIManorWorker-False.json`，均 ok，主页面 Metadata 8/8，工人卡 6/6，绑定问题 0。最终冻结与重制结果以主台账为准。
- development 的 UISevenDayLogin.Bind、Invalidate 将点击交给 Widget，并在列表绑定时取真实业务标识。目标 UIWidget.Ref 依次建立 Metadata、DelayInitialize、Bind，失败调用 Unref。工人列表沿用 SyncScrollRect 和 UIStatueItem 的释放方式，存实例 ID。六个场景槽与固定队列按源槽位序列化。模型用当前工程的 MiniwowTownSetup.ImportSkeleton 导入，当前实际使用默认 merc_10001。源码漂移检查为 stale，未刷新共享基线。

## 视觉与动态对应

- UIMainView 的 WorldBtn 使用现有 UIHome 的 Entry406/OpenClick。原生脚本为主城、六个动态点、defendBtn、oneUpBtn、sureBtn、leftFuncList/0、AuraCom/upgradeBtn 写入 TaskGuideTarget 和原手指。仅在显示实际控件时注册，UIFeatureUnlock 使用 1058 的 Function_1。
- ManorGameMode.OnLoadFirstResource、RefreshScene、OnDispose 管理六个资源实例、图集材质与退出释放。ManorResourceEntity.Refresh、Update、LoadWorker、OnFinish 通过 xian_0 至 xian_5 下的 start、end 插值，移动 Resource_i 的 case、res 与 defend。原场景 `assets_data_scenes_manor_466c87ee67c4814d9c1998572613a2fa.bundle` 解析出 468 个 Transform、148 个 SpriteRenderer、79 个 ParticleSystem、31 个 Animator。正交相机 y 为 -0.01，size 为 8.39。原 Sprite s_ld_01_bg 为 1080×1680，100 PPU。六条路径端点与 0.7 至 1.0 缩放均由 source.json.lines 保存。UIManor.Tick 使用当前距离、朝己方的速度及快照后经过时间更新场景点，倒计时取 endTime，画面不发结算请求。
- UIManorResourceCom.OnClick、UIManorResDetailView.OnClickCollect、UIManorResWorkerView.SortWorkers、OnClickOneUpBtn 与 OnWorkerChanged 对应详情、手选、按选中和空闲分组再按战力排序、预估、确认。工人卡和佣兵页使用真实头像，地图使用 SkeletonGraphic 的 walk_f。未加入他人、社交玩家、广告或秘境。
- UIAuraCom.Refresh 的六星、每星五级、阶段点及 Level+1 预览对应 UIManor.Blessing。BG 使用原 zhufu_bg_1。已解析 ManorMainPage、ManorResDetailPage、ManorResWorkerPage、ManorQueuePage、AuraMainPage、AuraCom、ManorUpLvPage 的 FGUI transition 列表，均为空，仍有独立的场景和粒子动画。提供的 extracted-resources/videos 五段是开场与抽取类视频，未见此玩法完整原版录屏。

- UIAuraResourceBubble 以 AuraTotalResources 原顺序过滤库存为正或属于 AuraShowResources 的材料。主界面四种余额用 ManorGlobal.Resources 在快照逐项查值。个人头像沿用 UIHome 的 hero_head_20032。ManorFunction 按位置及顺序生成祝福、佣兵两项，缩短两侧背景。支持单工人召回并选择、整队召回、升级费用与下级战力、购买人口二次确认、疲劳恢复药水数量调整。资源刷新沿用双页签，开放当前范围内操作。
- ManorProxy.OnManorAddItemNotice 将 Common/ManorResourceNoticeCom 放到 (0,228)。UIManorResourceNoticeCom.OnShow 格式化原紫色资源名后播放第一个 transition，完成时关闭。原件为 308×51 的 GLabel，in 的 n0、title、n2 在 0.4166667 秒内分别从 -309.5、-282、-56 横移到 -9.5、11、244，缓动 5，1.5 秒末设标题可见后关闭。制作脚本在 UIHome 和 UIManor 后置同一结构，按原坐标乘 1.5 序列化三个终点与 Text，禁用射线；运行时代码见 [ManorDeliveryNotice.cs](../../client/Assets/Scripts/Systems/Manor/UI/ManorDeliveryNotice.cs)。按到达顺序排队，通知不修改到账。
- 六路点流、资源 show 和 idle、六段飞入、刷新、领地等级与祝福升级粒子的原件、曲线与映射见 [EFFECTS.md](EFFECTS.md)。主页面按宽度缩放，场景居中、下方按钮贴底，其他窗口等比容纳，遮罩延伸到安全区外。配置、原件与制作输入的核对不能代替设备实跑。

## 原版一致性边界

- 当前以 UGUI 投影资源和 Spine，实际使用默认工人模型。未重建场景全部 SpriteRenderer、原服 Shader 和环境粒子。界面采用既有转换机制制作 14 层及独立通知，只处理当前范围内的状态和控制器。缺少同一玩法的原服完整录屏，安全区、窄屏间距、交互与动态实跑结论以整体验收为准。未由此获得视觉差异豁免。

## R1 集中修复输入

- 实看 Manor-R1 第一段 capture.mp4 的 28.139 秒。原工人超出六个点，底部头像为黑色剪影。原 `assets_data_spines_merc_10001_a79a3794ceb3fbd82327ec66dacc267c.bundle` 的 merc_10001_SkeletonData 原始字节偏移 72 为 fa ed 6b 3a，单精度 0.0009，角色根和场景 defend 的局部缩放均为 1，defend 的 y 为 -1.5。工程原生导入 Skeleton.asset 的 scale 为 0.01。SkeletonGraphic.UpdateMesh 取画布 referencePixelsPerUnit。制作侧将骨骼换算修正为 (780 / 8.39) × 1.5 × (0.0009 / 0.01) / 100，再乘对应路径透视缩放。PlayerHeadMask 改用 icon 彩色层，关闭 n52 黑色剪影。
- UIManorResourceCom 对应地图防守方头像和已派遣战力。UIManorResDetailView.OnShow 在自己的领地隐藏 defendPlayerCom，原位留给采集或调整阵容，打开派工前关闭详情。UIManorResWorkerView 依据在途距离和新报价速度预估，已按当前距离和报价时每单位耗时重算，空闲资源不会随等待自然抵达。
- UIManorQueueView 的己方队列标题、徽章、原疲劳横条、四个速度标记和提示使用同一套疲劳表。补读 FatigueCom、StoneOutputLabel 的实例 properties 和 CommonDescBubble、Manor/dot。UIManorRewardView.ResizeList 的原 itemList 宽高为 666×650，单元为 148，间距 0，中心锚定。可完整显示时让点击穿过列表进入 btnEmpty，超过四行才启用拖动射线。上述均为修改依据，整改后实跑效果由后续整体验收记录。

## 2026-12-17 追加 R4

原 UIAuraCom 187～205 按 AuraAttrs 逐个设置 AuraAttrItem 的 name 和 value。source.json 中两个文本框 y 均为 0，高 36，垂直居中。名称宽 109，auto=3。数值从 x=109 起，宽 208。development 的 ShopVisualRepair 在设位置前明确了锚点和 pivot。当前工程 MiniwowArenaSetup.Rect 以左上为锚点，以框中心为 pivot，初始位置按 x+width/2、-y-height/2 换算。Caption 使用原方正兰亭字体和垂直居中。R3 将 value 的左边坐标直接写进中心位置，且把 y 设成 0，导致半行偏移。

本轮保留 Draw 创建的数值框，不重新定位。名称只通过 SetInsetAndSizeFromParentEdge 的 Left 边调整水平范围，给描边留 6 个原版单位的间距。字号在名称自身范围内适配。主制作入口 PollManor 依次 dry-run 与 apply，UIManor 8/8 绑定。观察器只读实际 Text、RectTransform 和 cachedTextGenerator，未调用重排、未写业务。10 行在同一行容器内 y 均为 -27，名称右边界 154.5，数值左边界 163.5。短名称使用 30，三项六字名称使用 25。详见本机 R4 的 attribute-rows.json 与独立审片。

源码漂移检查仍为 stale，沿用上一轮已核机制，本轮复核现用制作方法与原件，没有刷新共享基线。五系统代码检查通过。ManorResource/check-1797471470864-architecture.json 与 R3 逐文件、行号、规则和消息对照无差异，9 条 OXA_CONDITIONAL 仍保留。编译、错误和代码日志分别见 ManorResource/compile4.json、errors4.json、verify4.log。
