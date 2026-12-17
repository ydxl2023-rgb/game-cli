# 第 27 章接续与观察

## 开放范围

[chapter.py](chapter.py) 复用 prepare_regions.apply_plan，先做 UnityCLI Excel 提供程序的 dry-run，再操作数字 ID 并回读。对话与开放投影可单独用 --apply 准备，--open 在 TaskChapter 先写第 27 章前两项再连接 26→27。26 原十项保持，27 的 NextChapterID 为 0。原数组是 62701、62702、62703、62704、62705、62706、62707、62708。后六条 Task 及原引导均保留。正式导出走 tools/town/export-scene-config.ps1，按现版本校验器拒绝回退到第 26 章或越过 62702。[导表报告](../task-config/validation.json) 列出当前派发与保留项。

[chapter_matrix.py](chapter_matrix.py) 对照原 tbchaptertask、tbtask、tbguidetask、能力清单与已安装数据，逐行读回 [24 条任务](conditions.csv) 和 [15 个引导动作](guides.csv)。其中 1 条雷恩对话、1 条首次、21 条次数字段、1 条祝福。次数目标 1、3、5 的条数依次为 3、1、17。62701、62702 无独立 tbtaskunlock 或 tbguidetrigger 前置。本表只证明静态映射。后续章节的实际派发与页面联验仍未开放。

## 机制与文档漂移

2026-12-16 运行 index_sources.py，结果 stale，559 项。变化含 development 的 HomeEvents、XEntity、XPluginManager 和示例项目等，未重写基线。实核 development 的 GamePlugin.ReadConfigFiles、TryGetExcelFields 以及 e2cs 的 ExcelInfo.TryParseRowDataInfos 从第四行取数据。产品沿用 IConfigData.GetName/GetData 装配并校验全部 readonly 字段、类型和重复项。development HomeSystem 的刷新、入口、OnDetive 及目标 XEntityManager.QueryEntity、XPluginUtility.FireEvent 的同步分发仍适用。产品沿用已安装实体和现有事件，入口由 HomeEntryRequested 排队转发，任务观察在村庄提交后同步发布。无独立领地任务存储键或 UI 计数器。

## 对话与世界入口

- 原 BuildingInteractiveModule.TriggerSetEntranceBubble 按当前未完成任务和建筑匹配，ConversationManager.StartConversation 读取原组，完成回调才调 TaskProxy.RequestTaskFinishTalk。1000040 从 Bro_60021/Collider 映射到 Navigate(60021)。本地 RecruitSystem.OnPresentation 与 RecruitEntity.FindStep 同时要求当前已派发且激活、前一次雷恩任务 61501 已领以及没有本次对话收据。旧 60321 与 61501 不再可选。沿用原兄弟立绘、3050 组 3050001 节点、说话人和文本。点击打字中的继续只展开原句。OnContinue 最终执行 ExecuteRecruit 并在成功后报告进度，手领 70001×10。取消导航仍走原 action 引用清理，未把对话页的跳过按钮当取消。
- TaskProxy 对章节 task.status=1 发提示，status=2 加 FinishedChapterTasks。PlayerProxy 的 ChapterTask 按该集合判断。UIMainView 的刷新进入 UIMainTabsCom.OnShow，WorldBtn 打开自己的领地。Home.xlsx 已有 World 406，HomeEntity.RefreshVillageResources 与 RequestEntry 均核 manorUnlocked。HomeFeature 只投影需要弹窗的 1058，使用原 Function_1。1022 同受 62701 门槛，ShowPopup=false，不重复弹出。ManorGlobal 同时保存二者的原门槛。没有借同门槛开放其他系统。
- GuideManager.StartGuide、Wait、GuideFinger 与结束分支对应已有 TaskGuideRunner.Start/Tick/Cancel、TaskGuideTarget.TryShow/OnDisable。原 Weak 引导只有 1058001 和 1061001 含 0.8 秒等待，1071001 只到 WorldBtn。首次用场景槽 3，资源由初始化配置及后续实例决定。GuideFinger 仅在当前实际按钮可点且通过首射线检查后展示。WorldBtn 与子页目标由原生制作流程绑定。

## 接续与结算

- TaskSystem.InstallTasks 和 OnClaim 调用 TaskCollectionEntity.AdvanceCompletedChapter，要求全章 Claimed 且有配置后继。26 未完成或待领时保留原章。RestoreSnapshot 按 TaskIDs 原序复用已存在实例、补缺失实例、保留跨章旧收据、forgeBaseline 与 forgeCarry。Restore 在数量变化时写回。ReconcileRewards 对经济已付、任务仍待领的记录按任务 ID 恢复。27 两项全领后不再派发，未来扩充同章时沿用补齐机制。这些是源码路径，运行覆盖以单独的实跑证据为准。
- 62702 的 81001×3 只由手领发放。HomeVillageEntity.DeliverManor 结算同一资源点时写入库存、唯一编号、待展示奖励及 RecordManorGather。首次只读 gathered>0。后续次数仅在已激活且确为 TwoParamCondition(-1,0) 的任务下按结算点累计。未关联的过滤器不计。旧进度缺少计数字典项时首次从已保存 progress 接续。重复投影不增加计数。63302 读 Aura 等级，依据本地规则 0 级起、逐次成功升一级。原 UIAuraCom.OnClickUpgradeBtn 与 AuraProxy.Upgrade 只证明消耗查询和成功应答更新，不证明服务器计数公式。没有读取 1003 Bless。TaskEntity.Apply 继续做身份、参数、绝对值和上限检查。

## 隔离验证入口

- [check.py](check.py) 无参数只核 R10 原件和链。实际位置是 client/Library/GameCLI/Continuous/MW055-R10/20261216-135621-c287b33f/checkpoints/00034.json，SHA-256 为 40b02fae1d6b0bd4448196b60102e41c89729fd3ea2b1fc6a987b98e08a47895。已离线核对 R9 00211 至 R10 全部 34 个链接和恢复标志。历史辅助输入，不能作为自然新档。旧固定关 101002 存在仅集结的编号，已另有通关，固定关 RecordAssembly 没有扣费。无待付随机副本、待确认招募、在售铁匠订单或塔与竞技场未完成结算。
- 操作者独占 Unity。先运行 build.py 加唯一英文数字标签，随后 check.py --execute 标签New。外部观察器只在历史缓存编译。复用 preflight_chain.execute、Mainline.enter、Access.home、History.close_first、真实指针、连续 MP4、finally 及双镜像恢复。单独预检核雷恩完整台词、手领和开放、完整重启、62702 引导至可点资源。
- [review.py](review.py) --execute 标签New --round 轮次用于整批。辅助输入严格从该历史原档派生，仅向隔离副本加入 83038×4、83028×1、83031×50。派生原件、前后哈希和差异在本机 client/Library/GameCLI/ManorResource/assisted。采集收益、领取、祝福、刷新和升级按实际业务回执分列。原始存档和视频只留在本机忽略目录。该脚本不作独立签收，受唯一整批轮次台账约束。
