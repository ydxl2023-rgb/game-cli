# 招募、角色与主城建筑动效抽查

2026-12-15，工作树 HEAD d41cd7b8。只读本机历史 MP4，先以 analyze-video 的 ui-motion 模式看整屏时间轴，再细查动作和相邻采样。前六段观察先于历史报告，G、H 为查读报告后补看的反证。秒数为各片内采样时间，取样间隔不能用作动画参数。无原版同步录像，无当前运行、射线、账本复验。

## 原片及独立观察

路径以 client/Library/GameCLI/ 为根，A–F、H 在下列目录追加 /capture.mp4。M 代表 MultiPartyBattle/acceptance/。本机 git 根 .ai-debug/video-analysis/capture/deep/20261215- 后接表中编号，G 使用可覆盖的 quick 缓存。

|片|目录与编号|可见过程|
|---|---|---|
|A|M 20261213-144432-party-hero-completion-batch/R05-natural-first-dynamic-paid-reveal-window-video，181614|0–1.607 三候选，2.9 进入遮罩，6.2、6.43、8.037 亮位变化，12.86 右位蓝光。15.632–16.177 两名快刀罗尔、两行关闭提示，金光盖底卡文字。16.237 单结果，17.6 回城。|
|B|M 20261213-093821-party-hero-batch/natural-upgrade-window-video，181616|2.182 列表底槽和数字先出现，2.226 画像齐。2.621 已上阵 5/6，黑卡仅蓝加号。3.1 英雄详情，3.9 技能窗，4.3 返回，4.47 再开，4.9–6.258 属性变化，6.4 回详情。7.152 盾战筛选仍缺名额字，7.8 部署，9.4 满员回列表。|
|C|MW076/20261214-090814-round04/repair-60017-window-video，181618|2.2 任务页、3.7 回城，5.837 接近旅店。7.651 出现计时，7.701–7.752 顶部空条，7.802 图文，8.055 绿勾。9.8 烟尘，10.0 下方对话，10.5 屋顶变蓝，15 回到入口。|
|D|MW076/20261214-090814-round04/recruit-window-video，181619|4.6 入页，5.7 暗场，13.9–14.342 左位爆光，17.3 结果，17.7 返回，18.9 再启，27.7 中位爆光，30.9 结果，31.3 换池，32.3 对话。两次仅凭稀采样无法判断是否另开新英雄页。|
|E|MW076/20261214-091619-round05/treatment-window-video，181622|0–2.675 对话、2.9 回城。未见治疗全过程。|
|F|M 20261212-130419-party-explore-early/007-actual-first-repair-route-flight-construction-window-video，181623|2.6–8.242 移动靠近，9.89–12.5 站定，13.4 顶部空底，13.8 切部署。没有可辨的完整建造过程。|
|G|Continuous/closure-trialview/20261215-094709-0f5b6da6/recordings-000001/clip-000001/window-video/capture.mp4|17.5–19.758 主城上下栏外露景，18.403 旅店蓝标、绿圈，18.704–19.758 飞币。21.809–23.875 旅店，24.9 回城，36.0 HUD 消失，36.7–39.736 招募三人，40.0 回城。|
|H|MW054/20261214-105718-late/0284-deploy-window-video，181940|3.4–4.586 黑卡加号下有浅色字，5.3–6.42 部署，7.2 顶部提示，7.9 回城。|

## 原作核验与处理

原版类指 research/code-study/managed/decompiled/HotUpdate/Zombie 下反编译件，资源指 extracted-resources/fairygui，产品类指 client/Assets/Scripts/Systems。FGUI 导出项可核尺寸与 ID，JSON 本身未解码完整层级、控制器、九宫格与过渡，未用它推定动画曲线。

1. **长屏 HUD 边缘有可见断层，待核设计差异。** G 17.500–19.758 的 16 个局部时间样本中，顶部深棕资源栏上方有随镜头变化的蓝天和树尖，下方导航条以下露出路面，左右录制黑边不计。历史 closure/REPORT.md 将本场标记为 1080×2400 模拟上 96 下 64 安全区。未见主按钮被截断，原版同条件素材缺失，不能把蓝色直接归为摄像机清屏。复核 UIHome 的背景和交互层是否同时内缩，保持按钮安全锚点，仅在确认背景断带后延展装饰至屏沿。短长屏均应边走边看，核资源栏和导航边缘连续性。
2. **旧版空位文案缺失，后片有反证。** B 原尺寸 full-frame-000002621ms.png 和 full-frame-000007152ms.png 均看不到“可上阵1人”。UIHeroMainView.RefreshHeroPage 187–193 在余量大于零时设置按钮标题并插到第一个位置，Hero/Components/DeployCard.json 为 mxzsbk34ek、154×230。现 UIHero.RefreshRoster 539–556 用全队容量差和 70900063，VMHeroCard.openPositions 绑定 SyncText，UIHero.prefab 30408–30413 引用实际文本组件。H 较晚录像已有字，不能将旧片判作当前必现。复测 1 个空位，切职业、重入、滚动回收后核文字和点击，复现才查列表重绑与资源加载。B 首帧空槽仅一次采样，先核冷开图集是否就绪。
3. **旧版招募透叠已调整。** A 细查 15.45–16.4，双像与两行文字分别属于新英雄和结果。Hero/HeroCallResultPage.json y07xbk34h0、Hero/NewHeroPage.json k25zbk34ey 均为 720×1560。UIHeroCallingView.OnHide 111–112 先开结果再放行新英雄，UINewHeroView.LoadEffect 用 e_chouka_2，CloseView 处理队列。现 UIRecruitCall.RefreshResultVisibility 341–347 检查奖励窗，RecruitSystem 852、884 在打开和关闭后刷新。历史 mainline-chapters-11-14/presentation/README.md 同类修正可对照。保留真实先后，复测待确认重进、奖励单独关闭、底卡恢复及仅一次响应。continuous-01-14/ROUNDS.md 的 starter F555→556 有单帧切换记录，非 A 中持续双像。
4. **空条与修复结算分开核。** Common/TaskFinishTips.json irqobk34n6，TaskProxy.Tips 545 起按配置延时、设标题、禁触摸并播首个过渡。UITaskFinish.PlayAnnouncements 先写标题再激活 scroll，历史 continuous-01-14/followup/REVIEW.md 记录分层淡出。C、F 起始底板先现无法据此判丢字，需读原过渡入场关键帧后决定。BuildingSystem.Repair.cs 164–199 到达才 PlayFlight，成功回调才发升级请求。C 未清楚辨出最后一币与提交同帧，G 为收款飞币，不能互代。补证以移动、最后一币、施工、换模、取消、中断重入逐段核对。

## 覆盖界限

仅上述样本，不代表逐章、全角色、全部建筑通过。缺原版同步动态、当前版同档首开和重入、短长屏同路径、密集气泡遮挡、满队与职业无匹配、重复转片、断点续显、治疗及建筑中断。历史 screenI 旅店缺料黑框见 continuous-01-14/followup/SCREEN-I.md，G 页面缩图不能复签蓝鱼零库存。未修改客户端或任何数据，未以录屏推断账本一致。

## 追加核对 · 主城入口与气泡

新增 I 片，Continuous/closure-resume/20261215-100054-7464df86/recordings-000001/clip-000001/window-video/capture.mp4，深查 182253。整屏 11.8 进城，14.7 日常，16.9 回城，21.4–23.9 接近裁缝，25.5 装备页三格底板，26.246 图标，28.1 交易详情，34.3 回城。细查 37.5–40，37.664 仍有意向图，37.828 开始红色属性反馈，38.156–39.139 飞币及 +185，39.794 切装备成功短句，41 返回交易。38.584 原尺寸帧右侧建造 1100 未压集市，入口和属性条分开。不得把这一帧当作密集场景全通过。

### 左上图案与标题

I 38.584、G 18.704 原尺寸对照。第二位是首充，绿头像叠蓝底及白蓝闪电。I 的白蓝高亮压在浅色“首充”附近，G 亮度较低时字较清楚。原研究包 research/config-study/tables/tbmainactivity.json、反编译 UIMainActivitiesCom.AddActivityButton/CreateEffect、UIHome.prefab 与图集对应如下。UIHome 刷新按可见项每三列排布，所有预制初始坐标相同不代表运行时重叠。

|产品节点|原表 ID|当前图形及证据|
|---|---|---|
|Entry101|1|商城 Main/hub_button_18，宝箱顶部青色装饰，原裁图 75×84|
|Entry104|2|首充原 Icon 空，Effect 为 e_ui_shouchong_icon_1。当前静图无 sprite 且透明，唯一 SkeletonGraphic 在此节点，animation 循环，普通和叠加材质，PMA 开。|
|Entry102|3|七日签到 Main/hub_button_29，80×84，右上 SignRedDot|
|Entry103|15–19|开服冲刺多条原配置共用 Main/hub_button_52，73×84|
|Entry105|6|成长试炼 Main/hub_button_31，73×84，右上 TrialRedDot|

四张图位于 extracted-resources/fairygui/Main/icons，正式图位于 Assets/Data/Widgets/Common/Icons，Main_ 前缀，透明补边至 84×84。首充图集原件在 extracted-resources/assets/data/spines/e_ui_shouchong_icon_1。images/haed、bj、bj2、effect/e_1_* 与 e_3_* 在同一图集。与 Assets/Data/Widgets/FirstRecharge/Spine 同名 skel.bytes、atlas.txt、png 分别逐件比对 SHA256 相等，前缀 d23ff16d、7d596eae、abad698f。未发现把七日签到或商城静图重复压到首充的证据。

直接按 tools/fairy_catalog.Reader 只读解 main_fui.bytes 的 m672bk34eq。Main/ActivityButton 为 84×84，icon [0,0] 84×84，effect [42,42]，title [18,52] 48×32。title 块 5 为 22 号白字，描边开关及颜色宽度字节 01 000000ff 40000000，即黑色宽 2。当前 Entry104Icon 下的 Spine 局部 y=-63，倍率 2.34，沿用原资源适配。Entry104Label 与图标同父，绘制靠后，浅色 26 号，132×38，仅 Text、RectTransform、CanvasRenderer，无描边。修正重点为高亮阶段文字对比度，保留现有位置和字号以免扩大点击区改动。

### 气泡触发与遮挡

- 原 BuildingHero.CreateChatBubble 通过 tipsPoint 加竖向 2.4 挂 Common/ChatCom。Say 默认两秒后关闭，负时长一直到显式 DisableChatCom。BuildingHeroStateRestQueue、BuildingHeroStateHealingQueue 按未解锁、满员、库存、价格分支发言，等待用 -1，退出和打断清理。当前 HomeInnWorldView 与 HomeHospitalWorldView 检查 Waiting 和真实原因，每帧重投，冲突消失后可恢复。G 18.704 医院外多人、未见多人发言，录像无法判定等待原因与人数是否匹配。
- 原 BuildingHeroChatState.OnEnter 可配对，BuildingChatManager.JoinParty 到首人面前 0.8，Conversation 有话题时交替发言，每次等 2 秒。BuildingHeroThinkState.CanSwitchState 有 Chat 概率 0.3，但构造只见 GotoExplore 进入候选，未证实聊天状态被调度。不能按每次更新 30% 或每两秒强制发言。
- 交易意向按行走或抵达后不足 0.5 秒，成功反馈按属性 2 秒、装备短句 4 秒。居民入口按可输入、居民有效、玩家胶囊与入口局部盒相交，见 HomeScene.IsNpcEntryVisible、HomeNpcSelection.IsNearby。修复按可修、忙碌或完成动画及页面状态，招募按 CanShowRecruitWorldEntry。医院旅店人数和收入另按建筑状态与可领余额显示。几类信号不能共用一个缩短计时器。
- HomeEquipmentPurchaseView.LateUpdate 先登记 HUD 和交易结果，修复 50、招募 58、居民 60、旅店 100、医院 110 按顺序占位。原 PlaceEntry 所有候选失败仍返回成功，且只看按钮自身。等待框原来冲突即隐藏，同一队列后来的框可能始终无位，隐藏子图也可能误占。意向和价格未进入该占位集合。I 仅见一笔，不证明多笔同时成交互不遮挡。原有结果间并行、极小屏无可用空间、多人发言与遮挡恢复均交独立复验。
