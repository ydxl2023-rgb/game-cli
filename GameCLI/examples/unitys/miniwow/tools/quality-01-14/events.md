# 1–14 章活动独立录像复核

2026-12-15。本机 analyze-video deep / ui-motion，按每片本地秒数先扫整屏，再聚合短区间，必要处核原尺寸。只读历史画面、现有逻辑及原作资料，未开 Unity、未改档、未写库。所有时间为采样点，不能充当派发、入账帧。以下路径从 client/Library/GameCLI 起，Continuous 下场次取 recordings-000001/clip-000001/window-video/capture.mp4。除礼包 438×778 外，以下详细取证录像为 444×790，录像尺寸不能反推画布安全区。

## 画面先行

|原片及 PTS 秒|整屏、操作和结果|
|---|---|
|Continuous/closure-daily/20261215-094307-1e27a1f1|13.777 多个绿钮，15.500–16.195「恭喜获得」中央空白，16.272 已回列表。保留旧异常。|
|Continuous/closure-dailywindow/20261215-095528-60c77824|15.900–16.401 两图标出现，18.000 回列表。20.000–20.288 第二次遮罩展开，20.863 号角和钥匙各 5，22.158 回列表。23.968–25.071 首箱预览，25.255 收起，25.623–26.358 右箱预览，25.990 读数遮挡。47.700 附近回登录，未由本片证明正常关闭。|
|Continuous/closure-sign/20261215-094526-c05f95fb 与 closure-signwindow/20261215-095913-80e1c1bd|前片 17.100 签到、17.700–18.000 奖励展开，38.544 已回登录。后片 16.331 章节页，16.461–16.983 城镇，17.114–17.506 签到，17.636 压暗、17.767 奖励，19.475 稳定，21.600 返回签到，22.700 首格勾、次日倒计时和旧底图余额 1340，25.300 仍在，25.400 回城，25.938 公告已展开，27.800 收起。未证明签到首开时与章节页之间必须或不应露城镇。|
|Continuous/screen-trial/20261215-083142-56989194、closure-trialview/20261215-094709-0f5b6da6|前片 20.300–23.295 试炼、24.200 回城。后片 55.197 城镇、55.394 进入试炼，55.980 首日数字清晰，首行 1/1，第二行 1/2。57.367 道具起飞，57.564–57.958 公告进入活动页上沿。|
|Continuous/closure-entry/20261215-095722-0960d559|14.600 活动、16.400 飞行动画、18.886 积分 2/120，登录 2 天行已上移，标题无遮挡。19.847 仍在试炼，19.984 城镇上方卷轴，22.400 已收起。早版公告覆盖未在此路径复现。|
|MW036/20261214-143856-R2/affected-window-video/capture.mp4|0.000 已在礼包，2.000 回城，4.800 遮罩、5.500 重入。9.000 英雄资料展开，10.000 多行说明，13.800 收起。16.900、18.500 奖励组合变化。20.600–21.012 礼包，21.149–22.384 中央确认框，22.521 回礼包。34.532 回城。无此片开始前的开启过程，不能据画面确认支付或入账。|

## 与原作、现实现及既有报告交叉核对

原作方法见 research/code-study/managed/decompiled/HotUpdate/Zombie。以 extracted-resources/fairygui 中 Activity 与 Fund 的页面身份及 tools 下解包组件实例为准。产品路径简写自 client/Assets/Scripts/Systems。既有记录见 tools/continuous-01-14/closure/REPORT.md，账本数字仅引用其复核结果。

1. **试炼未达标按钮仍显绿色，建议修正。** 094709 的 55.980 与 095722 的 18.886，同一未达标行在底部和首行都显示深绿底、亮白「领取」，与可领行只差亮度。growth-trial/ui/original.json 的 n48_o4qr LockBtn 和 n46_xgzx GetBtn 同位置 (483,56)、209×111、缩放 0.65、color 7。前者 gray=true、touchable=true，受状态与跳转控制器约束。UITaskActivityView.cs 696–739 区分领取与置灰提示。产品 UIGrowthTrial.cs 689–714 区分 Locked、ReceiveVisible、Explain，Data/Widgets/GrowthTrial/UIGrowthTrialRow.prefab 的 LockBtn 使用 RGB 均为 0.5 的乘色，保留绿色。按原件给锁定图文整体灰度处理，保留点击解释，复测 1/2 点击无新增收据、1/1 可领及排序后当前行。未观察到越权领取。
2. **每日右箱预览遮分。** 095528 的 25.990 右箱下方白尖角覆盖 60，预览框右边贴屏。daily-tasks/layout.json 的 BigBoxBtn 为 284×260、缩放 0.3。UIDailyTaskType2View.cs 185–200 按资格领取或向箱体开预览，UIUtils.OpenShowRewardListBubble 用目标半宽锚点。产品 UIDailyTask.cs 262、275 走 UIChapterTask.PlacePreview，按按钮世界角点及固定 33 偏移，未给下方分数留位。每日调用侧按箱体和分数整体边界定位，计入箭头高度和安全边距，避免改变章节道具预览。复验已领及未达两箱、右侧窄边，保留预览零消费。未取到原作同状态运行帧，不声称原版间距数值。
3. **每日奖励底部两条关闭指示。** 095528 的 20.863 屏幕下部同时见「点击下方空白区域关闭界面」及下层「点击任意处关闭界面」。上层提示偏暗。前者关闭奖励，后者属于每日页。截底前隐藏下层关闭提示，释放后恢复，核实际底部首射线及连续两次关闭。旧空奖框在该片两次奖励中均未复现。签到 22.700 的余额位于暗底截图，不能据它判漏发，历史核账为 1340→2340→2340。
4. **公告与礼包并发待查。** 原 TaskProxy.Tips 按 TipsDelayTime 等待。产品 UITaskFinish.cs 58–103 检查章节、奖励、签到、试炼、每日，已有播放中隐藏并保留 Animator 和剩余时长的逻辑。名单未含 UIFirstRecharge。礼包开启本身可触发任务观察，需在 61201 手动开启和公告已播再开两条路径核卷轴是否盖住礼包。如复现则纳入原覆盖判断，验证回城只续播一次。暂无该并发的画面证据。

## 进度与复验边界

- 61201。UIMainActivitiesCom.cs 473 请求 FirstRecharge，UIFirstChargeView 绑定英雄资料及日签页签，first-recharge/visual/layout.json 有 InfoBtn。FirstRechargeSystem 在手动页面展示后报 OpenSystem，自动弹出只记展示。需区分自动、手动、快速退出和重启。真实支付不在查看范围。
- 61431。DailyTaskSystem.cs 186–190 在 Presented 后报 OpenSystem。HomeVillageEntity.Daily.ReceiveDaily 分开处理任务与阶段。对照 daily-tasks/CONSUMERS.csv，ObserveDaily 实际来源为登录、随机集结、普通招募两条提交路径、旅店或医院收款，分别见 HomeVillageEntity.Daily、.Dungeon、RecruitEntity 及 .Dynamic、HomeVillageEntity.Inn 和 HomeVillageEntity.cs。仅 80001、2、5、6 各 10，理论 40。历史实领 30 及首箱。80003、4、7–11 所需业务未接，60 和第二池 90 缺实领依据，勿用其他事件代填。
- 61421 与 61423。UISignSevenDayView 215、246 区分日格及第七日，seven-day-sign/art/original.json 含独立 Day7Com、GetBtn、CloseBtn。VillageTaskObservations.ReportProgress 使用 sevenDaySignCount、growthTrialCount 的绝对值。后者取合法存档 tasks.Count，阶段分不能代替任务领取。GrowthTrialSave.Visit 记录登录，ObserveGrowthTrial 来自随机集结、招募、突破。历史 90001 有实领，尚缺后续签到日、批领、阶段箱、跨期、先领后跟踪和中途弹窗再续播。需另核旧档、重复点击、重启和真实消费者。
- 本次仅抽样，不签收全部动效、命中区、字体描边、九宫格和四档高度。优先补 1920/2400 安全区画面与真实点击，2160/2340 核几何。无新增运行、修复后实测或独立经济签收。

## 追加定位与实施边界

### 试炼飞行并非只经过重排行

- 094709 的区间 55.000–58.000 第 13 格，原尺寸 57.367 秒。第一枚星币左侧越屏，钻石、道具均向各自空紫框左上错半格，图标压到「每日登录」「圣印之塔」下沿，紫框盖住刚移上来的登录 2 天行。右下新出现的袋子与飞行图标是两类对象。
- 原 UITaskActivityView.HandleNotification 的 RefreshActivityTask 独立排序并更新，ReceiveActivityTaskRewards 从当前行 Rewards 第一个槽飞到 ScoreFlyAnimTarget，余项分别飞包。UIExtensions.cs 143–254 以槽中心投影到根，在消息层下一层放不可交互的完整 CommonItem，中心枢轴，沿用 startObj.scale。0.6 秒到达，积分终缩放 0.3，其他缩至零。BagImgCom 目标为根宽减 110、根高减 400，0.2 秒淡入，到达后特效、弹动、淡出。两种通知的原服间隔未知。轨迹掠过列表有源码依据，不应删动画或凭感觉推迟结算。
- 产品 GrowthTrialSystem.OnReceive 成功后 page.Fly 再发 HomeVillageChanged。UIGrowthTrial.MoveReward 将源 Icon 复制为飞行父图，再复制 Icon 为子图。UIChapterTaskReward.prefab 的 Icon 和 Frame 均锚左上 (0,1)，尺寸 231×235.5，原偏移 (115.5,-117.75)。子图仅把偏移置零，锚点仍在父框左上，导致框图中心错开。UIGrowthTrialRow.prefab Rewards 缩放 0.55，脱离该父级后以 1 起飞，相对原槽约 1.82 倍。BagImgCom 本身是右下 (-165,600)，与 1.5 换算相符。
- 建议飞行子图锚点与枢轴统一居中，保留原框内尺寸关系。用源框世界四角投到飞行父层，求起始尺寸与中心，按原目标缩放插值，避免直接套固定 0.55。保持不可点击，逐帧验起飞图框重合、左右不切边、飞包与积分分向、行重排及时、关页回收。另核 1920 与 2400 下袋子是否持续挡住操作。
- 灰态可先验证 client/Assets/Data/Widgets/Explore/ExploreLevelGrayscale.mat。该材质 _GrayPhase=1，启用直通 Alpha 和 CanvasGroup，Spine/SkeletonGraphic Grayscale 有模板测试。LockBtn 恢复白乘色并应用灰度，核文字、描边、ScrollRect 裁剪和实际点击反馈。未运行验证，勿修改共享材质影响探索。

### 每日预览与关闭

- UIDailyTask.Invalidate 运行时重设箱体宽高，不能照抄预制坐标。Threshold0–2 底中锚、中心 y=-23、高 43.5，标签延至箱底下 44.75。Arrow 高 33，原 PlacePreview 只从箱底算 33，尖角覆盖文字。用现有 thresholds 对应元素的实际下缘及箭头尖端做间距约束。可在绑定时传入当次阈值 RectTransform，避免闭包错用循环变量。上下翻转和水平限位后再核左右边距；维持箱体横向指向。任务物品气泡不应跟着加同样的位移。
- 原 UIFundTaskMainView.cs 47–49 明确给 bg 绑定 Close。产品 CloseClick 也是背景，自动验收用实际空白处查首射线，中心属于 Viewport。MiniwowDailyTaskSetup.Page 327–338 中 Dismiss 是底部 Text，raycastTarget=false；代码里的 dismiss 实为预览遮罩 Button，不能拿它隐藏文字。单独序列化提示引用，随 ownsReward 开关。DailyTaskSystem.OnClaim 将其置真后才 OpenWidget，UIChapterReward.ShowDaily 的 GrowthPopupBackdrop.Capture 会截屏再隐藏父画布，故要在截屏前隐藏提示。CloseReward、打开失败、退出、重入均核恢复。不要用关闭整页或屏蔽列表输入代替。
- UIDailyTask.Invalidate 对未达箱体同样使用 Color.gray 乘色，原 BigBoxBtn gray=true。应先核箱体图层和美术，再与试炼锁钮一起验灰度，不把彩色宝箱截图直接判为原作偏差。

### 消费者再核

- 80006 有一条本地候选缺口。BlacksmithEntity.cs 518 按店积累实际成交金额，635–640 的 Collect 加钱清零，HomeVillageEntity.ExecuteBlacksmith 最后 Commit(next)，没有 ObserveDaily。原 BuildingGameMode.cs 565–585 要求对应建筑有 StoreResCount 且不在收取，动画回调才 RequestReceiveBuildingGold。原 BuildingProxy 初始化及 ConsumableProxy.cs 232 明确写 StoreResCount，但 ForgeProxy.OnSellEquipment 只有装备、英雄和成交通知，未见同一写入。参数 -1 允许任意合格建筑，不能单凭该值推断原服装备店必计。若产品确认装备店独立收款属于该条件，只在 Collect 清零前金额大于零时对同一 next 按真实 buildingId 观察，连点空收、售出未收、税收均不得计。仍只完成 80006 一项，日上限不增加。
- 试炼另有 HeroEquipmentLevel，无须补 ObserveGrowthTrial。HomeVillageEntity.GrowthTrial.CaptureTrial 172 起查询实际 CountEquippedHeroes 并锁定已达成项。此次未确认其他已实现玩法能补齐未开放的每日七类条件。上述均为静态定位和录像回查，未改产品。
