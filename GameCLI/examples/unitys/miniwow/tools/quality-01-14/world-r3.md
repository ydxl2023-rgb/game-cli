# 主城第三轮交接

2026-12-15。Q06、Q13 以原作跟随为准。仅交代码与停止态原生场景操作入口，本人未操作 Unity、数据库、提交或手改 YAML。未自签运行效果。

## 是否全员排队

原作路径为 research/code-study/managed/decompiled/HotUpdate/Zombie。BuildingHeroAI.SelectAction 向派遣和普通英雄都提议休息和治疗，当前状态通过优先级及可打断条件切换。BuildingHeroStateBase.GetPriority 治疗出发和队列 970、971，休息为 1000、1001，购买为 99、100。BuildingHeroStateGotoHealing.Check 仅 HP≤80% 或当前主线 60104，GotoRest.Check 仅体力耗尽或 60110。两者对 Group≥0 直接送往服务点，HeroProxy 144–153 的 Group 来自当前集结 ack.group，与持久部署名单不同。组外走到 HealingWaitPoint 或 RestWaitPoint 加半径 2 的平面随机偏移。治疗到达时还会复查组别。

HealingQueue、RestQueue 在未开、满员、缺钱、缺货时按对应原因 Say(-1)，可服务时关闭聊天，打断及退出也关闭。BuildingHero 924–943 仅正时间会定时关闭。没有全员强制排队、同文合并、轮播、相机边界吸附依据。产品 HospitalEntity.Request 有健康、资源、可访问、离城、旅馆占用、重复访问等条件，并保留本地首次治疗例外。InnEntity.Advance 依据派遣体力请求，已有医院访问时让出。HomeHospitalRuntime 与 HomeInnRuntime 均仅在实际到达等待点且未被其他活动占用时呈现。没有将派遣或持久部署直接解释为原版正在集结。原服组内服务与本地集结暂停机制不等同，未改权限、AI、健康、生产、价格或队列。

独立核 qa2-world/20261215-105322-49e7b6f6/checkpoints/00001.json。按 HeroEntity.ReadHealth、HeroProgress.ReadBase 的 4101，以及 BlacksmithEntity.CaptureAttributes 的强化、词缀 4101 和 4113、星级万分比重算。英雄 125、129、133、139、127、143、141、138、137 依次 59.54%、28.15%、54.67%、62.72%、24.90%、33.81%、31.31%、41.64%、31.31%，全部医院等待。134、135、176、126 满血，未排队。前六人体力零，旅店记录为 Busy，不重复显示。该档 positions.jsonl 实际 visible 的 140 个观察点中原挂点与画面根偏差约 236–565 屏幕像素，WaitingCaptionProbe 取脚点加 2.4 投影与根位置，不是图文宽度。该问题来自原先全屏挪位。

## 原挂点、图形和层级

- BuildingHero 518、751、869–895 的 tipsPoint 为导航对象。等待、属性与成交挂点上移 2.4，行进意向上移 2.1。UIMountCom.OnUpdate 与 UIUtils.GetUIPos 242 仅相机投影、反转 y 和坐标转换，无安全区钳制。BuildingInteractiveModule 121–145 入口用 entranceBubblePoint 零偏移，操作框用 tipsPoint 上移 0.5，入口与发言分层。
- 只读解码 common_fui.bytes 原 ChatCom 根 88×69，背景 267×59，文字 244×29，文本 auto=2，背景随文字宽高关联。医院和旅店实际根 132×103.5，背景 400.5×88.5，文字 366×43.5，n32 48×27 原水平镜像。BuyEquipmentBubble 根 99×88.5，装备原 240×240 乘原 0.4，未改任何尺寸、镜像或图片。保留现有等待短句控件，未推断任意长文本换行。
- BuildingHeroStateBuyEquipment.FlyGoldAnim 的英雄 +1、建筑 −1、贝塞尔中点 +2、10 次间隔 0.1、单枚 0.25 秒。PopupMoneyCom 于成交后 0.1 秒取建筑 tipsPoint +0.5。HomeNpcSelection.GetTitlePosition 下移 0.5 后 HomeScene.GetEquipmentTitle 加回，故只在 Present 再加原 0.5。已删屏幕横移 150。普通进入按钮的近身资格保持，金额、入口均不再追逐其他图形。
- 解析 main_fui.bytes 的 MainPage 子级依次 TouchLayer、BubbleLayer、EntranceBubbleLayer、摇杆及 HUD。UIMainView 409–412 切换 EntranceBubbleLayer。UISystem.cs 115–127 按 WidgetLayer 排序。产品医院旅店已有独立背景层 0，主界面 center 1，成交原继承 PlayerInputCanvas 50。既有两个子画布各自管理服务生命周期，不将成交节点移入它们。复用原生增量方法给成交子树独立背景层 0，保持父输入层和同一投影，复验同层入口与角色图文实际绘制次序。

## 修改与交接

HomeEquipmentPurchaseView 移除屏幕求位、角点扫描、HUD 和人形全局占位、旋转尖角及无位处理。HomeInnWorldView、HomeHospitalWorldView 依原 visit.waiting 和 speechMount 直接显示，两个 runtime 去掉无用的反馈互绑。UIHome 不再收集占位。UIHomeBuildingEntries 的人员、收入、标题、开场患者、居民操作和 UIHomeRecruitEntry 沿原位置与可见条件，不吸回边缘。HomeScene.PlaceBuildingRepair 仅判屏幕相交，兼顾墓地与修建，不改位置。多名说话人本就相近的情形仍可能彼此遮挡；转回屏内应仍与原说话人一致。未保证密集时每条文字均可见。

停止态主控操作。MiniwowEquipmentPurchaseSetup 使用现有 client/Library/GameCLI/EquipmentPurchase/setup.request。每次投递一个 JSON，resultPath 用不同的 Library/GameCLI/Quality/purchase-layer-*.json。operation 依次 world-layer-preview、world-layer-apply、world-layer-verify。apply 同时传预览返回的 planSha256。沿用 MiniwowInnSystemSetup.InspectWorldLayer 的原件哈希、项目身份、场景关闭条件、保存重开、引用和屏幕边界校验，保留主控的独立 Sliced 修改。预览 before.effectiveOrder 应为 50，应用、复核 afterReload 应为 0，操作 ok=true、GUID 和引用不变。此次不要调用全量 Install。

漂移检查 stale，559 文件。复查 development 的 ShopVisualRepair 27、113–115 载入、保存、finally 卸载模式，具体场景增量采用本产品现有专用方法。对改动的 10 个 Home 运行文件和 2 个编辑器文件，Release CodeVerify 与 HEAD 同为 18 项，按文件、规则、信息差集为空。运行目录只有 HomeScene.Initialize 原 OX020 review，编辑器有原 17 项含样式错误，未借本轮改写无关代码。git diff --check 无错误，HomeInnWorldView 与 HomeRecruitScene 存在工作树换行提示。请主控执行全量开发检查和原生验证，独立复测 9 人队列、离屏再进入、路过其他入口、实点目标、+185、戒指回城、旅店与医院切换和抢占恢复。
