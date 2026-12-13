# 英雄页制作与核对

## 来源和复现

- 在产品根运行 `python tools/hero-system/ui/prepare_ui.py` 检查 65 个 CommonText 别名和 NumID。加 `--apply` 由集成者通过现有 prepare_regions.apply_plan 逐项执行 UnityCLI Excel dry-run 和正式写入，再走产品导表。
- `python tools/hero-system/ui/prepare_assets.py` 读取用户提供的原始 FGUI、控制器 Gear、星级映射、技能、物品、角色图标和当前工程已有模型。加 `--apply` 复原裁切图块原画布，写入选中原图及 [hero-assets.json](ui/hero-assets.json)。该表保留来源、原图和导入图 SHA-256、边界及原始身份。原组件、控制器、关系和过渡的读取结果在本地 `client/Library/GameCLI/HeroSystem/hero-components.json`。
- 集成者独占目标 Unity，刷新编译后，在 `client/Library/GameCLI/HeroSystem/page.request` 先写 `preview` 核查来源，再写 `apply`。每步等待同目录 `page.response`，并留存本次响应。原生制作器 [MiniwowHeroPageSetup](../../client/Assets/Editor/MiniwowHeroPageSetup.cs) 负责导入、绑定序列化引用、存预制、正式 Metadata dry-run 和生成。沿用 MiniwowBuildingPageSetup 的显式编辑模式请求和 MiniwowBattleSettlementClosureSetup 的 GenerateAt。首轮 UIHero 137 个字段，两个 UIHeroCard 各 19 个，正式生成响应合计 175。第 1 轮集中修复后 UIHero 164 个字段，两个 UIHeroCard 各 20 个，UIHeroStat 12 个，正式生成响应合计 216。全 390 张图输出哈希复核一致，导出后 57 个头像和 570 条技能图标路径均在清单中，技能 Name/Description 的 1140 个语言引用均命中 LanguageConfig。

## 代码、事件与提交位置

|原实现与依据|产品路径|提交与差异|
|---|---|---|
|UIHeroMainView.RefreshHeroPage、SortByPower、SortHeroes、OnClickHeroItem，UIHeroMainCom.RefreshHero，HeroProxy.CanCompose、CanUpStar|UIHero.RefreshRoster、OnCard、Select，VMHeroCard.heroId|按职业筛选。可上阵空位居首，已上阵按现有战力倒序，未上阵依次为可合成、已有、未拥有。可合成和未拥有按 Sort 倒序。可合成卡直接发 ReqHeroCompose，详情切换至未拥有时另有合成按钮。红点按专属片余额计算。|
|HeroDetailPage、UIHeroDetailView.OnShow/Refresh/ToNext/ToLast，UIUtils.ShowHeroSpine|UIHero.Select、Step、RefreshDetail、ShowModel|切换职业、上一个、下一个和返回均无提交。新选择重置使用通用碎片。原 FightModel 的八套已导入骨骼沿 UIHeroReward.Invalidate 和原 idle 循环。其余身份显示原 BodyIcon。原包未见 hero_bg_3，已按用户批准使用新制的品质 3 图，清单记录生成来源。|
|UIHeroDetailFragCom.Refresh、HeroProxy.Compose，NewHeroPage|UIHero.PieceHint、Compose、OnCard、ShowResult|仅专属片。合成足额发送意图，HomeVillage 成功后才显示 AcquiredVisible。原激活页面采用原 e_chouka_2、职业图标、品质、星级、技能和已导入的 Spine，未导入骨骼的身份采用原 BodyIcon。未实现服务端活动、跳转付费获取或额外奖励。|
|HeroProxy.GetHeroStarAndTier，UIHeroDetailStarCom.Refresh、RefreshFragmentBar、OnClickStarUpBtn，UIHeroUpStarDetailView.BuildLevelDescs、OnClickUpStar|UIHero.Star、RefreshPieces、Upgrade、ShowSkill、Confirm、Dismiss|三小星一阶，读取当前 CostValue。前后技能 ID 不同时显示所有版本及解锁/升级确认，无变化沿原直接提交。不足只反馈。确认发 ReqHeroUpgrade，附展示时身份、星级、通用开关，取消不提交。通用只补差额为用户批准的本地规则。|
|HeroData.GetAttribute/GetLevelExp，UIHeroAttrDetailView.OnShow|HeroCard.Capture、UIHero.Attributes、Equipment|属性页取等级经验区间与 HeroStat.Capture 的三组属性，原顺序下保留两列和点击说明。未获加成按真实输入展示。装备图标和跳转只接现有铁匠，宠物与多槽强化留在范围外。|
|HeroProxy.UpStar ACK、UIHeroStarUpView.OnShow、HeroStarUpPage.t0/in、RewardPanel.in|HomeSystem.PresentHero、UIHero.ShowResult、AnimateResult、CloseResult|先收到 HomeVillageChanged 的新快照，再用已审核快照计算差额。结果展示、关闭不重复扣片。原第 2/24 秒板面、第 5/24 秒标题延迟和 0.75 秒技能脉冲按 unscaledTime 驱动，原部分曲线以接近的原生插值表现。|

## 框架及适配

源码漂移检查为 stale，未刷新基线。开发参考 UIShopProductCell.OnDestroy、产品 UIBuilding.Bind/RefreshFormulas、UIBattleDeployment.Invalidate、UIHeroReward.Invalidate；核对目标 UIWidget.Ref、Unref、Send、MetadataSyncFactory 中 SyncScrollRect、SyncGroup、SyncSprite、SyncImageAmount，另核 FancyGrid 同步器。保留 UIWidget、VM、WidgetMetadataPrefabGenerator 和 UISystem 页面生命周期。动态列表使用 SyncScrollRect，Viewport 的直接子项包含隐藏模板和独立 Content。每个模板绑定自己的 Metadata，点击按展示身份发送，业务状态保持在村落侧。

原 720 宽坐标乘 1.5 映射到 1080，沿现有 Match Width 和 ViewportSafeArea。上下区域分离锚定，未上阵列表与模型区伸缩，确认和结果居中。详情、属性、技能、确认和获得页采用同一页面内独立显隐区域；确认长文采用整体滚动，技能气泡首级和后续等级分区滚动，原富文本保留颜色，不处理 Buff 链接跳转。控件可达性、动效、代表画幅及运行时证据由独立整批验收另记；制作和静态核查不代替验收。

## 第 1 轮集中修复对应

- 按 [媒体缺陷 M1–M4](acceptance/media-r01.md) 统一修改。UIHero.ClearFeedback 在换人、返回、关闭浮层、重试、勾选和成功时释放原 TipsBar 并清空内容。未改变交易提交时点。无关村落变化不再重造同一批英雄卡。
- HeroDetailStarCom 预告新增独立 ChangeClick 图标和完整前后版本。技能预览、确认、升星结果和获得展示均通过 ShowSkill 指向点击的版本。UICommonSkill.OnClick 和 UISkillDetailCom.FormatLevelDesc 对应 Anchor、VersionText，后续版本按各自 UnlockStar 标红门槛且灰色显示，实际已解锁版本用深色展示，确认目标单独高亮。497×484 的 SkillDetailCom 使用原 Common 气泡和指针、首级与后续两处独立滚动。确认 BlurClick 和叉号均取消且不提交，BubbleDismissClick 只关闭最上层说明。
- UIHeroAttrDetailView.OnShow、RefreshAttrs、OnClickAttr 对应 UIHero.Attributes、ShowStat。基础、加成、特殊分别按 14、8、26 项投影，使用原 677×683 面板、两列滚动、可选图标和独立说明气泡。新列表只增加 UIHeroStat、VMHeroStat 模板，沿 SyncScrollRect、VerticalLayoutGroup 和正式 Metadata。
- UINewHeroView.LoadEffect/Refresh 对应原 UIHeroReward 中已绑定的 OperationArrowRenderer，复用 720×1560 的 e_chouka_2 渲染面，随获得页关闭释放。已安装骨骼含 125、127、129、133、138、139、143、145，其中 138 复用 FirstBattle，145 由 MiniwowTownSetup.ImportSkeleton 正式生成。128 未找到对应源骨骼，沿原 BodyIcon 展示。390 张图、八套骨骼和效果预制的可视行为仍按独立复验范围结论报告。
- 页面固定文案制作时按导出 CommonText 和 Language 写入预制，不新增静态标题 VM。65 条中 60 条为语言引用，5 条纯参数或格式片段按导表器原样保存，动态字段使用 CommonText.Get。当前实现不含运行时切换语言后重载预制文案。

## 第 2 轮集中修复

- 升星确认的说明区域使用已导入 common_bg_6 并着浅米色。VersionText 保留已学深棕、当前目标加粗绿色、门槛红色，未学版本改为深灰。确认与技能气泡共用同一套颜色。属性图标使用原白色图的透明度并着深棕，标题下等级行及列表各下移 18 个原坐标单位，避开卷轴标题，滚动区域高度不变。
- 对照 HomeSystem 中 60002 建筑入口、MasterSystem.RequestActivation 和 ActivateSystem。原先英雄装备入口直接发送 BlacksmithOpenRequested，首次使用时订阅尚未建立。现在通过 SystemActive 请求 10008，系统就绪才发携带所选英雄的完成事件。仍由 BlacksmithSystem.OpenBlacksmith 仲裁解锁、修复和所有权，原村庄入口默认主英雄。
