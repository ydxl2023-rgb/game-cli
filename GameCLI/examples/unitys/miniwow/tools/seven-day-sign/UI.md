# MW-039 入口、页面与反馈

本记录区分源码事实、Miniwow 实现与尚待验证的玩家流程。原始方法均在 research/code-study/managed/decompiled/HotUpdate 下，界面侧目录为 Zombie，协议为 zfoocs。表源为 research/config-study/tables，组件解码与图集索引见 [art/original.json](art/original.json)。下文客户端路径以 client/Assets/Scripts/Systems 为根。

## 开放及引导

|原作调用及数据|本地交接契约|
|---|---|
|ActivityProxy.IsOpen 从 ActivityMap 读 open。tbactivity 类型 4，tbactivitybase 1002，tbfeatureunlock 1018 要求 ChapterTask 61420，ShowPopup 为真。|Master 安装 10017。SevenDaySignSystem 在 HomeReady、配置前置任务领取后调用 HomeVillageEntity.TryGetSevenDaySign。按 HomeFeature.RequiredTaskID 查 IsClaimed；未开放和全部已领均隐藏、锁定入口。原服活动状态及时间算法不能从 ActivityMap 倒推出。|
|UIMainActivitiesCom 按 tbmainactivity 顺序先筛 IsOpened 再从池取按钮，前三项为商城、首充、签到。AddActivityButton 绑定红点 112001，OpenActivity 打开 Activity/SignSevenDayPage。超过八项时外侧七项，其余抽屉。|沿用 Home.xlsx 的有序入口与 UIHome 已有 SyncGroup。签到原图 Main/hub_button_29，路由 SevenDayLogin，EntryID 102。按可见数重排，实际活动前序变动时 BindKey 更新索引。红点由本地待领状态 1 驱动，领取后刷新。当前产品只有五个活动槽，没有可触发八项以上抽屉的配置。未验证原服推送、礼包追加和抽屉分支。|
|TaskProxy.GotoTaskGuide 读取 JumpType。tbtask 61421 位于第 14 章第 6 项，ReceiveSevenDaySignReward 条件 98，EmptyCondition，目标 1。tbguidetask 1055001 → 1055002 都是 Weak、NeedSave=false。UIUtils.GetChildCom 对列表数字执行 ScrollToView 和 ItemIndexToChildIndex。|首步 Main/MainPage/ActivityButtonListCom/Activities/2 仅在实际第三个可见活动为签到时命中签到按钮。第二步 Activity/SignSevenDayPage/GetBtn 绑批领按钮。复用 TaskGuideTarget、TaskFingerAction 和实际射线检查。MW-078 配置时须核实前两项真实可见与弱引导目标。无专用任务 ID 分支，页面打开和手指点击都不提交任务观察。|
|UIMainView 在主页面展示时按签到、首充等顺序排队；UIPopupQueueManager.PopupSignSevenDay 用 UID 和 DateTime.Now.Day 去重，OnHide 发 TriggerPopup。|当前存档内按设备日期的日号记弹窗。HomeReady 和功能解锁提示关闭后检查。首充有待展示签到时让位，签到关闭通过 SevenDaySignClosed 继续首充。原服记在入队时，本地记在页面加载且能投影后，避免加载失败吞掉当天展示。弹窗标记与累计登录日分离。|

历史 [positions](../task-dialogue-guide-foundation/matrix/positions.csv)、[conditions](../task-dialogue-guide-foundation/matrix/conditions.csv)、[guides](../task-dialogue-guide-foundation/matrix/guides.csv)、[deferred-targets](../task-dialogue-guide-foundation/matrix/deferred-targets.csv) 保持原样。父任务自己的 70001×10 与签到批次分开结算。

## 页面、数据与反馈

- UISignSevenDayView.OnInitialize/OnShow 向 ActivityProxy.RequestSevenDaySignInit 取 day、reward、nextTime。SevenDaySignRewardMeta 有 int needDay、status、itemId、itemNum。原版 UIUtils.FormatTime 用毫秒，Miniwow 的快照为 Unix 秒，最后一小时仅显示分秒。页面使用设备时钟和村庄提供的下一日边界；Home 会话持续时按真实时间检查跨日。离开页面后会话仍能跨日，离开 Home 时停止时钟。
- UISignSevenDayView.Refresh 读第 2 项的职业和名字，Type 保持 0。OnClickHero 按第 2 项是否已领改查第 7 项，仅在 ShowType 为 Hero 时打开英雄泡。原表第 7 项是 70021 万能碎片，故第 2 项已领后点击标题不会强开英雄。单槽仍能按其物品或英雄显示详情。第 2 项 30145 通过 HeroActiveEffect.HeroId 关联 145。普通物品读 taskRewardDisplayConfig，英雄使用 blacksmithHeroConfig、heroGrowthConfig、HeroEntity.ReadSkills、heroAbilityConfig、heroDescriptionLinkConfig。详情分支以现有首充同源气泡为依据。
- 原组件 SignSevenDayPage 720×1560、SevenDayMiddleCom 139×189、SevenDayBigCom 153×391，解码均无 transitions。UISevenDaySign 的 Days 复用一个 VList，六个小槽与一个大槽按 SyncGroup 直接子节点顺序一次绑定，刷新修改各自 VM。第二格为高级底，第七格独立样式。未来日状态 3 按 GearLook 用 0.7 透明度，领取遮罩仅状态 1 出现，已领显示勾选。原待领特效 e_ui_qiri_kelingqu_1、e_ui_qiri_kelingqu_2 及待机 e_ui_qiri_daiji_1 随原生节点启停。
- RequestSevenDaySignReceive 仅把 day 发给服务器，showRewards 是本地表现选择。主按钮传 0，单格传 needDay。ReceiveResponse 返回 code、days 和 reward，原 ActivityProxy 回调转交奖励并再拉初始化。Miniwow 由 TryReceiveSevenDaySign 成功后才投影，普通单领从槽中心按 UIExtensions.FlyItemAnimation/FlyToBag 飞向右下 BagImgCom，0.6 秒移动并缩小，触发 e_ui_wuping_huode_1 和背包缩放淡出。英雄单领及批领复用 UIChapterReward，按本地返回顺序逐项展示。原服具体合并、转片后的展示回包仍缺证。
- 框架 SyncClick 每次赋值追加点击监听。共享奖励页只绑定一次，按本次所属章节、日常或签到指派关闭动作；签到关闭后触发 SevenDaySignRewardDismissed 交 RecruitSystem 恢复已持久化英雄队列。UIChapterReward 借用签到页面的 Canvas 与 GraphicRaycaster，关闭时 GrowthPopupBackdrop.Release 恢复。加载时屏蔽重复输入，原页 BlurBG 和 CloseBtn 均关闭。UISystem.OpenWidget 回调再次核状态，CloseWidget 数组重载经 loadingMap 取消旧请求；非缓存页面停用释放截图、飞行动画与文字链接回调。SyncSprite 自带请求身份与解绑清理。
- development 的 SevenDayLoginSystem.GiveReward 为空，UISevenDayLoginSlot 为 FancyViewCell，不能提供本作签到交易或七槽异构布局。目标框架 SyncGroup 适用于固定异构槽；SyncScrollRect、FancyView、FancyGridScrollView 面向模板增删或虚拟列表。共享奖励弹窗保留原 SyncScrollRect。

## 证据和待验边界

开发期静态检查输出在 client/Library/GameCLI/MW039/code-ui-{SevenDaySign,FirstRecharge,Home,Task}.json。原生生成见 dry1.json 和 apply1.json。对 SHA256 为 7FD2A4C2765CD882D414F16DC8394F8FD59FE0323257229571A6E3A4CF5DCF0A 的 UISevenDaySign.prefab 只读核对，页面 52 项、七格各 13 项 Metadata 名称和顺序与 VM 声明一致，每项唯一组件本地引用可解析。此项仅为开发静态核对。

第 11～14 章仍关闭，现有合法主线不能触发 61420 和 61421。待 MW-078 按合法顺序开放并自然领取前置，再联验入口排序、公告和自动弹窗、两步手指、射线遮挡、点空退出、普通及英雄反馈、重开与迟到回调、日切、漏登、第七日、重启及失败恢复。各尺寸和安全区的真实点击、原片动态对照、任务成功收据须实际取证。本记录没有用预制静态检查、历史档、纯逻辑试验或其他页面的录制替代上述玩家流程。

## R1 集中修复与复验范围

独立验收指出签到结果页没有启用物品查看。原 UIRewardView.OnRenderItem 调 UICommonItem.Show(reward)，UICommonItem.ConstructFromXML 绑定 OnClick，英雄走 ShowHeroBubble，普通物品走 ShowCommonBubble。原奖励弹层与每日槽位都要能查看，不能以底页已实现替代。

UIChapterReward.ShowSevenDaySign 仅对本次真实返回行启用 InspectVisible 与 InspectClick，沿用该预制已有的可射线透明按钮。签到底页保持输入禁用。查看时 UISevenDaySign.InspectReward 将已完整绑定的 DetailLayer 移至奖励页根的最上层，沿用源安全区锚点，按实领行 itemId、实际按钮及当前库存刷新。英雄技能、词条和物品详情可逐层退回。奖励页 Close / Deactive 经 ReleasePresentation 先归还并清理全部详情，再恢复底页的 Canvas 与射线。签到页停用也会触发清理。未对章节、日常或税收行开启查看。

开发静态检查见 client/Library/GameCLI/MW039/code-ui-fix-SevenDaySign.json 与 code-ui-fix-Task.json。首轮预制哈希只对应修复前生成。复验关注重制预制中的 DetailLayer、结果行真实点击、气泡层级及遮挡、关闭气泡仍在结果页、关闭结果后英雄队列、重开和异常停用。自然开放前不得声称这些交互已实测。
