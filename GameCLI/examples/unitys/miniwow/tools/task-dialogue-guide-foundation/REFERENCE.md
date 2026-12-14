# MW-076 源码依据与配置契约

工作目录均相对 examples/unitys/miniwow。原代码在 research/code-study/managed/decompiled/HotUpdate，表在 research/config-study/tables。原客户端网络 TaskMeta 是服务器投影，未取得服务器内部任务计数实现。沿用已批准的本地实际业务收据和已发布观察，未用模拟协议修改结果。

## 原方法、目标实现与差异

|原方法和字段|本地接入|证据与边界|
|---|---|---|
|Zombie/TaskProxy.RequestTaskInit、UpdateTask、OnTaskUpdateNotice、OnTaskListUpdateNotice，TaskMeta.id/value/status|TaskSystem.InstallTasks、OnProgress，TaskCollectionEntity.Restore/OpenChapter，TaskEntity.Apply|本地 Active/Completed/Claimed 对应 0/1/2。Claiming 为同步事务中间态，不落盘为第四种业务状态。章节数组与目标见 matrix/positions.csv。|
|UIMainView.RefreshTaskCom、OnClickTaskBtn；UIChapterTaskView.Refresh、OnRenderTaskItem、OnRenderChapterItem|HomeSystem.OnOpeningClaim，UIHome 的 TaskClick、ChapterClick；TaskSystem.Chapter.cs、UIChapterTask、UIChapterTaskRow|待领奖在先，进行中其次，已领最后，同组按章节数组。后续章仅标签，未开启七章。任务页已有真实行按钮、双滚动区域和奖励格，未沿用原 FGUI 虚拟列表，使用目标包 SyncScrollRect。|
|TaskProxy.TaskReceiveRequest，UIUtils.ShowRewards，UIRewardView，HeroActiveEffect|TaskEntity.Claim、HomeVillageEntity.Grant/Commit、RecruitEntity.ActivateReward、HomeRewardView.PlayTaskRewards、UIChapterReward|主城场景奖励过滤英雄激活。任务页先显示整包，关闭后通知招募系统消费待展示收据。任务状态与经济分键，恢复说明见 SAVE.md。|
|TaskProxy.UpdateTask 的 GuideConversationID、GuideConversationDelayTime，TaskProxy.Tips|TaskSystem.OnProgress、ScheduleDialogue、StartDueDialogue、UITaskFinish|原毫秒延时，完成事件与领取解耦。Home 有前台操作或招募页面占用时延后打开，避免在高层晋升页背后播放。中断从组首恢复。|
|ConversationManager.GetConversationList、UIConversationView.StartConversation/EndConversation，BuildingInteractiveModule.TriggerSetEntranceBubble、TaskProxy.RequestTaskFinishTalk|RecruitSystem、RecruitEntity、UIRecruit、ConversationReveal、UIHomeOpening.Dialogue|配置中完成对话与建筑任务对话分别由引导动作和真实业务回调消费。开场取水救火救援保留 HomeOpeningRuntime 的实际业务路径，不能用播放结束代替。详见 DIALOGUE.md。|
|GuideManager.StartGuide、CompleteStep、GuideFinger、SelectExploreArea、PopupTips 和 UIGuideFingerView|TaskGuideRunner、TaskGuideTarget、TaskFingerAction、TaskGuideMask、HomeSystem、BattleSystem、ExploreSystem|TbGuideTask 的组收据与正边解释见 GUIDE.md。15 个 tbguidetrigger 不并入主线图。主线所有 1107 个原条件为 true，无正失败边。未据此宣称运行过非平凡表达式或正失败边。|
|Scene 入口、地图和英雄页|BattleSystem.OnMapGuide 接收 ExploreMapPage，HomeSystem.OpenGuidedRoster 复用 UIHero、HomeEntity.RequestRoute，HomeSystem.OnTaskPresentation 将 Tips 的数字参数映射到公共文本|1000017 还被 109 个物品引用。页面实际回调与引导对象按所有权清理，事件发布本身不能证明已显示。|

## 框架与资源

- 仓库 development 源码索引检查为 stale，保留原索引，不覆盖跨产品漂移。对照 development MailSystem.OnActive/OnDetive、HomeSystem、UILoading 与目标 client/LocalPackages 的 QueryEntity、FireEvent/PostEvent、XCoroutine.Run/StopCoroutine、UISystem.OpenWidget、CloseWidget(Type[])、loadingMap 与 VM 绑定清理。实体保留业务规则，系统具名订阅并在停用取消。沿用项目的程序集扫描及导表注册。
- 本地清单 research/chapter-two-original/DefaultPackage_106.202611191278.bytes 经 tools/prebattle-fidelity/recover-assets.py 校验 assets_data_ui_atlas_task.bundle，220711 字节，MD5 68a86fb95e38e7a9ca78be6a3c547f86，CRC 1ca79aa5。原件索引见 research/downloaded-bundles 下同名带哈希的 provenance.json。此恢复发生在初步盘点之后，取代 matrix/README.md 中未找到包的初始结论。ui/layout.json 与 ui/decode.py 保存原组件和解析方式。
- propTask.xlsx 的原始主线行按源表保留，只使用 TaskChapter.NextChapterID 已开放链和 TaskSetting 的既有能力任务。新增 AutoUseItemIDs、TaskRewardDisplay，propRecruit.xlsx 增加 5 组 6 行，propCommonText.xlsx 增加对应语言和章节固定文案。以 tools/town/export-scene-config.ps1 官方导出为准。初次 RecruitDialogue 历史固定集合拒绝，tools/recruit/verify.py 已按原表逐行验证新增组。语言表原外语列无翻译。工具目录的临时工作簿不能覆盖后续修改。
- 正式原生装配入口是 client/Assets/Editor/MiniwowConversationSetup、MiniwowChapterTaskSetup、MiniwowChapterRewardSetup。先预检后保存，按原生 Metadata 和 Unity 生成 meta。正式资源位于 client/Assets/Data/Widgets 的 Task、Home/UIHome、Recruit、Common/Icons。只复核本次引用的素材。未手改生成代码、bytes 或 YAML。

## 追加专项

源码检查 evidence/drift04.txt 共 196 项变化，未覆盖共享基线。再次核对 development HomeSystem.OnDetive、目标 UIWidget.Send 的同步 DispatchRequest、XPluginUtility.FireEvent 和 XCoroutine.StopCoroutine。原 UIMainView.RefreshTaskCom 给 taskBtn.data 绑定 TaskMeta，OnClickTaskBtn 读取当时的 ID、状态。对应 UIHome.InvalidateOpening → OnTaskClick → HomeSystem.OnHomeShortcut，现有村庄提交会同步刷新显示，因而限制单帧仅消费一次任务快捷按钮，不延迟下一帧输入。TaskCollectionEntity.RestoreSnapshot 先验证收据，ReconcileRewards 只认 HomeVillageEntity.HasTaskReceipt 的已提交经济结果。原 UITradeMarketView 用 BuyBtn，UIMainTipsCom 的 1064003 配置为 buyBtn，仅对该市场行路径兼容大小写。原主线强引导 5 个均为对话，UIGuideFingerView 的内圈 0.2 秒及外围强弱逻辑分别有实际帧观察与方法检查。
