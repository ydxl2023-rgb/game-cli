# 开场、章节与医院九单复核

这是开发复核记录。联合独立审查单列，本文不消耗专项轮次。路径相对产品根。原始条件取 PostgreSQL 开工快照 client/Library/GameCLI/Joint83030/baseline.json 各 definition.acceptance 前三条，第四条是 12 月 29 日补验提示。

## 证据与复验方式

- 原作代码 Z 为 research/code-study/managed/decompiled/HotUpdate/Zombie，GuideManager 在其上一级。静态反编译不能推断服务器规则。原表位于 research/config-study/tables，导出位于 client/Assets/Data/Jsons/Excels。客户端定位相对 client/Assets/Scripts/Systems。
- F 为 tools/chapter-one-closeout/acceptance/final-fresh-01，独立结论见其上级 REPORT.md、SUMMARY.json。P 为 tools/prebattle-fidelity，后于 tools/opening 文档，修复细节见 VIDEO-20261130.md、DETAILS-20261201.md、NEW-HERO-UI-20261201.md，原录像时间按 VIDEO 文内记录引用。G 为 tools/task-dialogue-guide-foundation。J 为 client/Library/GameCLI/Joint83030，每段编号的 phase-N.json 为游戏内探针，ledger-N.json 为同批业务快照，实际按下、释放和命中见 ../hits.csv，本次视频与版本判定按主报告和独立审片。
- 产品目录执行 python tools/joint83030/scene/replay.py。结果 history.json 有 69 份输入散列。逐项比原始任务、语言、JumpType、导出表达式、节点类型、组、存组、成功及失败指针。原表全部 1594 行 FNextID 均为 0。21 组旧档重进的 phase、water、tracked、status、tasks、save 六字段按解析值整体相等。历史录像不能证明当前改动。
- pwsh.exe -NoProfile -File tools/joint83030/scene/run.ps1 调实际已编译程序集，不启动编辑器。结果 domain.txt。读取历史观测的完整任务数组和章节字段交 RestoreSnapshot，未写入任何玩家档，也未指定或改变任何任务进度、奖励收据或业务完成状态。空库存为新建默认 DTO 的拒绝测试。自然建造输入来自 F/initial-hero-accepted-before-stop，旧版迁移输入来自 F/before-claim-60101。操作的是内存中候选，未持久化。此项验证事务拒绝和迁移规则，屏幕反馈与 SQLite 持久化分别看运行证据。

## 按原始条款逐项核对

|单与条款|原作依据|现有实现及修复|证据及边界|
|---|---|---|---|
|006.1 进行中导航、完成领取|Z/UIMainView.OnClickTaskBtn:689、UIChapterTaskView:114|Home/UI/UIHome.OnTaskClick 锁同帧身份，HomeSystem.OnHomeShortcut 核 ID 和状态，转 OnVillageAction 或开场领取。招募确认时禁止 HUD 越过对白|G/independent/round05.md，1.923 秒导航、13.089 秒双击单收、14.931 秒再前往。J/175210-f82a4 报告 22.682 秒 TaskClick，phase-5 到 60002|
|006.2 待领优先、无剧情抢播、重入|Z/TaskProxy.GotoTaskGuide、GuideStoryController.Story1_3、Story2_3|TaskCollectionEntity.GetTrackedTask 先扫章内 Completed。HomeOpening.Reconcile 以 Claimed 为推进门槛；刷新不重置招募打字机|domain.txt 13 份自然状态含 12 份 Completed；J/175210-f82a4 phase-2、3、4 均 60001；J/175248-4d4c0 phase-9 仍 60002。G 第五轮重启后收据唯一|
|006.3 语言表和安全区|tbtask.TaskDescription、原 MainPage 与 ChapterTaskPage|UIHome.InvalidateOpening、Task/UI/UIChapterTask；UIHomeOpening 对话遮罩全屏，前景安全区|history.json 18 条文本逐字相符。tools/opening/DIALOGUE-BACKDROP-FIX.md、G/independent/round01.md 及后续修复。四高度覆盖按本批统一媒体清单，首战截图不代证章节页|
|007.1 井及三建筑可达|Z/GuideStoryController.Story1_2、Story1_3、Story2_1 至 Story2_3|HomeOpening.GetWaterPoint 与 CanCollectWater 分离；HomeOpeningRuntime.Rescue、Move、AdvanceOperation 使用真实路线和位置，UIHomeOpening.Resources.LateUpdate 投影气泡|J/174722-041b3 phase-0→1，175210-f82a4 phase-0→2，175248-4d4c0 phase-0→4→9。首井摇杆、次井 ResourceClick，两次取水均 10|
|007.2 捕获跨 UI|Z/UIJoystickCom.OnTouchBegin；用户已确认固定摇杆，原始触点重定位不沿用|Home/Scene/HomeSceneInput.BeginPointer 检查 IsBlocked，MovePointer 仅核归属和输入门禁，EndPointer 取消后校验阻挡|tools/player/fixed-joystick-review.md 和 fixed-joystick-independent.json，真实 Graphic 起手拒绝、跨 UI 拖动、释放归中、失焦暂停。当前拖动看 J 中 drag 记录|
|007.3 离场释放|Z/GuideStoryController.RegisterMessage、退出销毁|HomeSystem.OnDetive → UninstallHome，退订、取消引导、关闭所属 Widget、销毁 Runtime。UIHomeOpening.Unref 停演出、逐字、飞行、影片并解除场景|tools/opening/interruption-evidence.json；chapter-one-closeout/acceptance/final-suite-01/opening；本批返回登录与重启见联合运行记录|
|008.1 非零跳转|Z/TaskProxy.GotoTaskGuide:390、tbtask.JumpType、tbguidetask|HospitalSystem.OnPresentation 60018，HomeResidentGuide 60017/60019，RecruitSystem.OnPresentation 60021/60004，TaskFingerAction 引导真实页面|history.json routes 包含 14 入口、21 次节点、19 个不同节点，逐目标对原表。F 全章自然链及 REPORT.md 旧 60021/60004 导航失效复验；G/independent/round04.md 手指及遮罩。未把逐条解析当作逐个当前窗口点击|
|008.2 后继、重复、取消、恢复|GuideManager.StartGuide、GoToStep、CompleteStep:431|TaskGuideRunner.Start 替换已有动作，Tick 选成功或失败边，Cancel 使迟到回调失效。当前章无需构造不存在的正值失败后继|domain.txt 真实 Wait 计时替换、后继、取消、无接收者 Navigate 失败终止。G/independent/round04.md 的组确认、晚完成与 16 遮罩组合，第五轮重启恢复|
|008.3 引导完成不算任务完成|GuideManager 与 Z/TaskProxy 分开|TaskGuideRunner 仅保存引导组，TaskSystem.OnProgress 与 OnClaim 分别处理观察和领奖|G/independent/round05.md，正常前往后 60330 仍跟踪。F 各 before-claim 按业务条件观察|
|010.1 五阶段快照|Z/GuideStoryController.Story1～5|HomeOpeningScene.Invalidate、ShowVillage，开场三火→交易行恢复→医院倒塌、清障→招募→村民恢复。本次补齐 ResetWell 双隐藏|history.json historicalStates；F/phase-Introduction、phase-FetchSecondWater、phase-ClearDebris、phase-AwaitRecruit、initial-hero-accepted-before-stop。P/opening-runtime.json 日志覆盖火圈、HUD、动画和气泡；改动后第五段需当前窗口数据|
|010.2 重登不重扣、不重发|OnGetWater、Story4_2|HomeOpening 按阶段还原水量，RecruitEntity.RecruitInitial 唯一 heroId 门槛|F/carrying-first-water、carrying-second-water、debris-cleared、initial-hero-accepted 的 before-stop 与 after-restart 全等|
|010.3 外观与等级分离|ExtinguisBuildings 与 tbbuildinglevel|HomeOpening.hospitalStage 仅决定模型；HomeOpeningScene.RefreshBuildingModels 另读 BuildingEntity|F 14 份 phase 均无建筑业务等级，进入 60101 后修复才写 1|
|011.1 取水10、消耗10|OnGetWater、Story1_3|HomeOpeningConfig 水 83011，五个图标、倍率 0.7；OpeningRescue[1] 扣 10，耗时 1.5 秒|P/VIDEO-20261130.md 原录像 00:50、00:52、01:02，e_jiaoshui_1-native.json；J/175210-f82a4 phase-0→2 水 10→0|
|011.2 商人与模型|ShowNPCs、ExtinguisBuildings|HomeOpeningScene.Invalidate 交易行模型、火和 merchant 同步|J/175210-f82a4 phase-0 商人隐藏，phase-2 merchantVisible=true、merchantAnimation=idle。tools/opening/auction-evidence-restore.json|
|011.3 完成待领|Story1_3 的 3043|HomeOpening.Thanks→Claim，TaskClaimRequested 后才 Reconcile|J/175210-f82a4 phase-2、3、5 和对应 ledger；F/completed-60001 重启对|
|012.1 剩5再清空|Story2_2、Story2_3|OpeningRescue[2,3] 各5；UIHomeOpening 按阶段显示|J/175248-4d4c0 phase-0、4、5、9 分别 10/5/5/0；18 秒后两次操作分别命中旅店、医院|
|012.2 不可跳步|Story2_2 的 3053 回调|HotelThanks 不接受操作，继续后才 CarryHospitalWater；CompleteOperation 再核位置和水量|J/175248-4d4c0 phase-4 旅店老板显示、60002 Active，28.877 秒对白，38.344 秒救火，47.966 秒领取|
|012.3 倒塌和重登|ExtinguisBuildings(60018)|SecondClaim 映射倒塌，未产生建成等级|同段 phase-9、10，F/completed-60002 重启对与 tools/opening/second-evidence.json。旧 second-export.log 缺失，复算当前导出；未重建旧日志|
|013.1 3 秒清理和 1 秒救人|Story3_1、Story3_2|OpeningRescue[4,5]，HomeOpeningRuntime.AdvanceOperation，HomeOpeningScene.ShowClearing|J/175359-3392e phase-0 烟尘活动、phase-1 RescuePerson 烟尘停；P/clearing-effect-runtime.json 检到11粒子2工具，P/VIDEO-20261130.md 原36曲线。旧 third-export.log 缺失，当前导出重算通过|
|013.2 自动领取|Story3_2 FinishTalk 后 TaskReceiveRequest|ReportCompletion 只在最后一步按 AutoClaim 投递|F/phase-RescuePerson 的 60003 Active，phase-AwaitRecruit 为 Claimed，60004 Active。tools/opening/third-evidence.json|
|013.3 中途退出|原两次到达，断点策略属本地实现|清理完成保存 RescuePerson；ThirdComplete 恢复重报观察|F/debris-cleared 重启对，tools/opening/THIRD-RESCUE.md 中断回放；不声称注入每个崩溃窗口|
|014.1 接收唯一并移除临时形象|Story4_1、Story4_2、tbhero[125]|沿用 TownVisitor 单 Actor，受领后隐藏临时模型与血条，演出结束继续复用该实体。RecruitInitial 禁止重复|F/phase-AwaitRecruit 无英雄，initial-hero-accepted 两份英雄125；tools/hospital-system/acceptance/OLD-MW019-MW020-INDEPENDENT-R.md 实际后继本人。新时序需当前录制|
|014.2 关闭即领|GuideStoryController.HandleNotification(NewHeroPageClose):177|旧实现至黑幕结束才领取。改为关闭时请求，成功回执推进 60101 才显示 3045；已领未确认时重登续播，黑幕结束仅确认村庄|P/NEW-HERO-UI-20261201.md 的历史获得页只能证素材与命中。当前关闭前后、重登及演出完成以 J 运行回执为准|
|014.3 20/100 不覆盖成长|Story4_1、Dungeon/DungeonAttrUI.InitExploreAttrbute|原先缺脚下血条。MiniwowOpeningHealthSetup 复用原几何并绑定 Home 包原图，HomeOpeningScene 只写渲染器 PropertyBlock。独立实际生命仍按 HeroEntity.ReadHealth/ReadMaxHealth 计算|P/DETAILS-20261201.md:40 旧缺口。G/independent/round05.md 已实测英雄125最大生命576，不能按100覆盖。新血条须核样片|
|016.1 60018 一次扣费|tbbuildinglevel[60018001] 70001×280|BuildingEntity.GetUpgradeStatus、Upgrade 核等级、已有收据和成本；HomeVillageEntity 提交候选|domain.txt 19000→18720，等级1，唯一60018001，重复与重建均拒绝。F/before-claim-60101 真实旧账|
|016.2 不足反馈|Z/PlayerProxy 条件、原物品 70001|60018 实测由 HomeSystem.OnHospitalRepairPresentation 处理，UIHome.ShowHospitalShortage 复用公共提示条及 TEXT_HOSPITAL_NO_GOLD。普通建筑另由 BuildingSystem.Repair.TryCreateRepair 处理|domain.txt 空库存拒绝 DTO 全等。history.json 的通用提示与医院区分。181047 首次实测 279 金拒绝且账本全等，提示被遮挡。修复后见 SELFTEST.md|
|016.3 剧情与正式修复、迁移|Story3/4 和 60101 分离|先倒塌、清障、初始模型，后正式建造。HospitalEntity.Migrate 独立补服务状态|F/phase-ClearDebris、phase-RescuePerson、phase-AwaitRecruit、before-claim-60101。domain.txt 旧档无建造收据迁移一次，再迁移拒绝，未补造历史收据、未重扣|

## 轮次和已知边界

开工库 006、008、010、011 为 in_progress，007 为 planned，012、013、014、016 为 review。分别核 progress_notes、completion_evidence 与原交付。006 引用 076 第五轮，008 引用 076 第四轮，G/ROUNDS.md 保留原三轮及用户追加两轮。007 有 2026-11-25 固定摇杆专项。010、011 有 11 月 26 日首段与交易行验测，012、013 有同日分段验测，014、016 同日五任务验测，016 另有医院 UI 研究。上述九单未找到逐单正式编号的独立验收台账，不将未编号解释为历史零轮。015、017、025 的 12 月 3 日独立验收保留早期失败候选。076、054 及历史建筑、英雄专项均不据此重开。固定摇杆按用户明确约定；单 Actor 复用和旧档演出断点为本地技术方案，不能推定原服务端行为。旧材料未证明战力横幅、任务条全部高光均与参考一致。

## 实施依据

在仓库根执行 python skills/oathx/references/development/index_sources.py 报 stale，560 文件，不刷新基线。核对 development/client/Assets/Scripts/Systems/Home/HomeSystem.OnActive、OnDetive、Refresh 和目标 UISystem.OpenWidget<T>、CloseWidget(Type[],Action,bool)、CloseWidget(Type,Action,bool)，沿用回调就绪、即时关页与移除 loadingMap。XPluginUtility.FireEvent 即时交给任务所有者，TaskSystem 通过 PostEvent 在提交后通知 TaskClaimed/TaskChanged。保留 RuntimeSystem 具名订阅，并在 UIHomeOpening.Unref 成对释放。新演出复用既有英雄、任务收据和 recruitmentAcknowledged，无新存档字段。数据导出及资源复核只针对上述范围。

原始血条位置取 extracted-resources/assets/data/spines/hero_20025/_subassets/Transform/1933750588994885270 与 1981211766851114223，两个 HP 均为 y=-0.08；attrbar/_subassets/Transform/2049297780220374941 的 hpBar 再偏移 -0.08，缩放 0.6/0.1/0.1，原 mesh 为 10210。hpbar0 与 hpbar2 的底和红前景对应 fight_bg_4_0、fight_bg_4。战斗 UI 同名贴图尺寸 59×13，原场景贴图 48×8。沿用 MiniwowBattlePassageSetup.BuildGatheringHealth 的 quad 几何，仅在制作时复制 hpBar 子树，无 BattleGatheringHealth 脚本、士气条或碰撞体，材质与原图归 Home；具体构建和视觉结论由集成报告给出。
