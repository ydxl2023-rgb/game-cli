# MW-076 原始资料与实施前消费者矩阵

基线 HEAD 1464eb3c，含工作区已有 MW-077 改动。2026-12-14 查 development_tasks 时 076 planned、077 done。这里记录实施前的静态对照。所有条目均未在本矩阵工作中独立运行验收。实际变更、验收轮次及业务证据以父目录交付为准。

运行 python build.py 读取产品 research/config-study/tables、research/code-study/managed/decompiled/HotUpdate、propTask.xlsx、已有预制与 chapter-task-capabilities.csv。需要 openpyxl 和 rg。只覆盖本目录派生 CSV 和 summary.json。consumers.tsv 是人工核对的实施前证据，重算不改变人工结论。Excel 使用完整加载以免旧 dimension 截断尾行。条件 owner 以 MW- 为前缀，已有指存在真实输入，部分指特定口径或消费者待补，外部指仍需玩法工单。所列规则记录当前本地机制。原客户端通过 TaskProxy.RequestTaskInit、UpdateTask 接收 TaskMeta，无法据此反推服务端计数窗口。

- positions.csv 逐位置保留 tbchaptertask.TaskId 数组顺序。原表、任务清单和正式 Excel 的条件参数、奖励及章内顺序已断言比对。nextLocal 是本地实际开通到第六章的门控。conditions.csv 连接所有43种类型与数据来源、缺口及所属工单。ListParam 两处均为 CommonId.Id 单项、Num=0，药剂或英雄姓名不能替代售出装备 ID。原客户端没有多元素或 Num 非零算法。已核 TaskEntity.Matches、GetObservedProgress 和 VillageTaskObservations.ReportEquipment。装备历史索引见 tools/equipment-system/STATUS.md。
- rewards.csv 按 tbitem.Id 展开类型、图标、AutoUse、UseEffect、所有任务引用。TaskProxy.TaskReceiveRequest 分 Popup、Scene 与活动 Backpack。主城将 HeroActiveEffect 分出单独反馈。HomeVillageEntity.Grant 以快照和 receipts 提交。60753 的30138在 propRecruitResult 第7行对应138，RecruitEntity.ActivateReward 还校验 RecruitHero 和 BlacksmithHero，已有实跑见 tools/home-structure/FINAL-REVIEW.md。三类 GiveTotemEffect 必须有 MW-044 的真实授予，普通库存不能替代。
- entries.csv 列出各入口的配置记录、引导解析和去重可达数。unconfirmed 为只有表字段证据的入口。tbfeatureunlock 全80条 UnlockGuideID 为0，PlayerProxy 开放弹窗后取第一个正入口。UICommonItemBubble、UIEquipmentPaperView、UIHeroItemDetailView、UIItemUseView 等消费 JumpInfo.Id，194个道具跳转中109个指向共享1000017，另有11个非章任务指向它。UIExploreMapView 解锁按钮、BuildingInteractiveModule 和 UIBuildingPanel 另有场景入口。6个 tbtaskunlock 全是 SideTask。GuideSystem 查 TbGuide，15个 tbguidetrigger.GuideID 均未命中 TbGuideTask。后两套表不并入主线图。
- guides.csv 的 main=True 是主线两字段280+5个入口沿正数 NextID/FNextID 的并集，其他行含上下文候选。非章1028007指向缺失1028008，另4个非章直接引用未解析，详见 summary.json。原 GuideManager.StartGuide 以 GroupID 判已触发，替换时中断旧组。CompleteStep 先按 NeedSave 持久组，再按成功 NextID 或失败 FNextID 分派，非正结束。主线无正失败边，正式条件表达式均为 true。不得套用其他系统的并行、条件或后继。
- dialogues.csv 按 tbconversation 实际行序列出53组61行和三张附图，关联 NPC 任务及上下文节点。TaskProxy.UpdateTask 于 status=1 分别按 TipsDelayTime、GuideConversationDelayTime 毫秒调度。ConversationManager.GetConversationList 按组过滤，UIConversationView.OnShow 首0.3秒屏蔽，tbglobal.ConversationSpeed=0.05，下一步先补全再换行，跳过走 EndConversation，隐藏停计时。BuildingInteractiveModule.TriggerSetEntranceBubble 核当前未完成任务和建筑类型，专属回调才发 RequestTaskFinishTalk。开场救火救援与吹哨另依赖真实操作。

## 动作与页面证据

|原方法|产品消费路径与待核点|
|---|---|
|GuideManager.GuideFinger / UIGuideFingerView.SetFinger|TaskFingerAction + TaskGuideTarget。原每0.1秒最多10次查找，ActionMask 0.2秒，弱引导点外中断，强引导四块遮挡，dian 循环。serializedTargetPrefabs 只核静态精确键，253/817命中不能证明页面、动态绑定或射线。|
|Wait|TaskGuideRunner.OnWait，参数单位秒，需核取消及迟到。|
|Navigation|HomeResidentGuide、RecruitSystem、HospitalSystem。原按建筑路径等待 PlayerNavigatingFinish 或中断，产品表达式传建筑数字 ID，需核各目标到达和页面就绪。|
|ShowMain|HomeSystem.OnTaskPresentation，原 BackToMainView 后推进，需核遮挡页退出。|
|StartConversation|RecruitSystem.OpenGuideDialogue，核行序、重入和真实结束，5个主线 NeedSave 全为此类。|
|OpenUI|原主线只用 HeroMainPage、ExploreMapPage。后者 BattleSystem 消费，前者实施前缺少相同参数的接收证据。|
|SelectExploreArea|原直接检查 unlockedArea 再选中。ExploreSystem.OnAreaPresentation 实施前等待选区操作，需核20区锁定与成功后继。|
|PopupTips|原直接显示文本后推进，正式表达式 Tips(20001)，实施前缺少对应接收证据。|

UIMainView.RefreshTaskCom 按数组先待领再进行中。UIChapterTaskView.Refresh 按 TaskProxy.OrderTasks 的 1、0、2 稳定排序，已领数为2态数。OnShow 两列表归顶，OnRenderTaskItem 重绑领取及跳转，未完成时清空领取事件，跳转先回主城。原 Guide/ConversationPage、Guide/GuideFingerPage 元数据均720×1560，Guide/Components/GuideFinger 为300×300，元数据明确未解码控制器及转场。两版 DefaultPackage_106.202611191278 与 202611271075 清单列有 Task_fui.bytes 和 Task_atlas0.png，assets_data_ui_atlas_task.bundle 哈希 68a86fb95e38e7a9ca78be6a3c547f86。检索时未在已提取 FGUI 和资源台账定位该页实体，未据代码推定像素布局。

## 最终状态

Task 原包已通过项目工具恢复，实际哈希、原生布局和制作入口见 ../REFERENCE.md 及 ../ui/layout.json。summary.json 和 guides.csv 已按第二轮原生注册重算，targets.csv 关联各个手指键和节点。consumers.tsv 与 conditions.csv 的 baseline 代表实施前分类，品质 0 汇总和当前上阵人数回落已补，随机胜场与税收按 MW-072 保留绝对累计。后段 NPC、外部页面和业务收据仍须联验。最终运行状态和原始证据见 ../DELIVERY.md。
