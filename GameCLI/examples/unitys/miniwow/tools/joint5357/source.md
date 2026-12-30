# 第 114 章原始资料和验收边界

2026-12-30 开工基线 1e78f7277。以下依据来自产品目录内已提供的资料和本地消费者。原客户端收到协议结果后的表现可由反编译方法确定。服务器内部计数、派发条件与何时进入循环没有对应服务器代码，以已批准的本地规则为准。本页不代替实测收据、审片或独立签收。

## 章节和终止

- [tbchaptertask.json](../../research/config-study/tables/tbchaptertask.json) 第 113 章按 64216、64217、64261、64262、64220 排列。第 114 章按 64221 到 64227 排列。原表只含 ID 和任务数组，末行没有第 115 章、刷新周期或循环目标。正式本地后继应为 113 → 114 → 0。
- [ChapterMeta.cs](../../research/code-study/managed/decompiled/HotUpdate/zfoocs/ChapterMeta.cs) 同时携带 id、status、list、finishedTaskIds 和 loop。[TaskProxy](../../research/code-study/managed/decompiled/HotUpdate/Zombie/TaskProxy.cs) 的 RequestTaskInit 与 OnChapterInfoUpdateNotice 从回包读取 chapter.id 和 chapter.loop 并替换当前列表。UpdateTask 写任务状态，完成提示走 Tips，GotoTaskGuide 仅启动非零 JumpType。本地全领即停、无循环或刷新、保留已领状态的批准见 [D-PRE 交付第 114 章契约](../mainline-preflight-mw053/DELIVERY.md)及[末章交接](../mainline-preflight-mw053/HANDOFF.md)。
- [UIMainView.RefreshTaskCom](../../research/code-study/managed/decompiled/HotUpdate/Zombie/UIMainView.cs#L551) 先按章内顺序找状态 1，再找 0。无目标进入状态 3，任务绑定清空，章节标题为空，章节按钮在非循环模式仍可点击。OnClickTaskBtn 无绑定不跳转，OnClickChapterBtn 打开章节页。[UITaskCom.Refresh](../../research/code-study/managed/decompiled/HotUpdate/Zombie/UITaskCom.cs#L24) 是建筑内的任务提示，无目标直接隐藏。
- 实读 [main_fui.bytes](../../extracted-resources/assets/data/ui/atlas/main/main_fui.bytes)。用 [decode_ui](../first-battle/fidelity/exact/decode_ui.py) 的 load_package('main') 和 component(ITEMS[pid]['lhvt4v']) 解出 Main/TaskButton，大小 340×62。普通底 n0 供 0、2、3，完成底和扫光仅供 1。n2 组只供 0、1、2，n4 只供 3，文本“敬请期待”，左上角坐标 (104,11)，116×39，白色 28 号常规字。ChapterButton 的 ba1ybk34c7 保留非循环页 n3 和 title，运行时设空标题。详见[原始组件位置](../home-ui/COMPONENTS.md#mainchapterbutton)。这里的静态结束文案不产生新任务或完成提示。
- [UIChapterTaskView.Refresh、OnRenderTaskItem、OnRenderChapterItem](../../research/code-study/managed/decompiled/HotUpdate/Zombie/UIChapterTaskView.cs#L68) 用状态 2 统计已领，按 TaskProxy.OrderTasks 的 1、0、2 顺序排序。任务行读取原描述、进度和奖励，仅状态 1 设置领取回调。后续章数为总章数减当前章，因此 113 应列一个“第114章”预览，114 应为零行。旧版第 113 章已经截断时按总数仍会预览 114，预览不能证明可派发。全领后应可查看第114章(7/7)，不得再出现未领奖励或导航。TaskProxy.TaskReceiveRequest 区分章节页 Popup 与主城 Scene 两种反馈。

## 业务依据

从 [tbtask](../../research/config-study/tables/tbtask.json)、[tbguidetask](../../research/config-study/tables/tbguidetask.json) 和 [tbfeatureunlock](../../research/config-study/tables/tbfeatureunlock.json) 回读。七项均为 3，单项奖励均为 70001×10000，合计 70000。表内 JumpType 的节点均为弱引导，NeedSave 为 false。下表原始类型编号与本地枚举编号分开处理。反编译路径以 [HotUpdate/Zombie](../../research/code-study/managed/decompiled/HotUpdate/Zombie) 为根。

|任务|原始条件与引导|原客户端方法及本地结算口径|
|---|---|---|
|64221|112 AssembleAreaQualityRandomBoss (20,0)，7000071～73 先回主城，选 20 区，开探索地图|LevelProxy 管理 randomEvents，DungeonProxy.FinishGroupBattles 分固定与随机结算。按已批准的地区历史胜次，BattleSystem.ReportSearchProgress 以区域归并真实 victories，品质参数 0 汇总全部品质。异区、败北或只集结均不计。|
|64222|141 ManorGatherResourceTimes (-1,0)，1071001～02 引向 WorldBtn|ManorProxy.RequestCarryResource 的防守分支发 ManorCollectRequest。本人自采或防守实际到账才经 RecordManorGather 记一次。|
|64223|143 ManorPlunderResourceTimes 空参，9014001～06 经 WorldBtn、1.2 秒、抢夺、首位邻居、res_3|RequestCarryResource 的进攻分支发 ManorLootRequest。本人的进攻方取得资源才计，实际收益按 yieldRate 结转。|
|64224|145 ManorCheerOthersWinTimes 空参，1073001～04 经 WorldBtn、0.8 秒、助威说明|ManorProxy.RequestHelpResource 发送领主、资源点、受援方、工人。原说明为“通过其他玩家分享的链接，可助威他人采集”。沿用[批准的本地双向邀请](../manor-plunder-cheer/CONTEST.md)，以邻居和争夺详情进入，受援方获胜且本人仍在该方名单才计，资源归胜方。|
|64225|73 HeroRecruitmentCount 空参，1000003 导航 Horn_60004|HeroProxy.RequestCallHero 每单提交 multipleCall、useDiamond，成功写 CallResult。RecruitEntity.RecordCallTaskProgress 随成功常规订单写 taskCalls，倍率及重复转片不放大。|
|64226|80 PVPTimes 空参，1025003～12 经玩法页、排位、对手第 5 行和五名英雄到挑战|PvPArenaProxy.StartBattle 使用 PvpRankChallengeRequest，RequestViewVideo 另走回放。ArenaSave.Settle 将实际战报与 arena.activeCounts 一并保存，胜负均计，历史 participation 供累计条件。|
|64227|163 ForgeAnyEquipment 空参，1041001～10 从 WeaponStore_60002 经推荐、打造、结果到交易操作|ForgeProxy.ForgeEquipment 发送建筑、图纸和数量，成功将 equipMetaList 插入库存。TaskCollectionEntity.ActivateForgeTasks 记录签发基线，TaskEntity.GetObservedProgress 读本期新增入库件数和旧档 carry，交易与购买材料不算打造。|

80 条原功能开放定义中无一引用这七个 ID。PlayerProxy 的 ChapterTask 分支查询 FinishedChapterTasks。HeroCall、Pvp、Manor 分别依赖 60217、61501、62701，抢夺另受 ManorPlunderConfig.LootOpenLevelLimit 等级 2 约束。功能已开放、引导有定义和业务结算成功须分别核验。

## 生产实现和离线回归

- [TaskSystem.InstallTasks、OnClaim、OnRewardsRegistered](../../client/Assets/Scripts/Systems/Task/TaskSystem.cs) 在旧档恢复、实际领取和中断补偿时沿用 [TaskCollectionEntity](../../client/Assets/Scripts/Systems/Task/TaskCollectionEntity.cs) 的 AdvanceCompletedChapter。任一未领、无当前任务或后继为 0 均停止。OpenChapter 拒绝重复 ID，新章依配置顺序一次派发。ReconcileRewards 按经济收据补齐未确认领取。PrepareChapterRewards 只预热当前和有效后继图标。UIChapterTask.RefreshChapters 与 OnChapterScroll 共同控制后续标签数量及空窗口。
- development 的 HomeSystem.Refresh 先用 XEntityManager.GetSingleton().QueryEntity<T>() 获取本地实体再使用。核对当前 LocalPackages/com.oathx.entity/Runtime/XEntityManager.cs 中无参泛型查询及 TaskCollectionEntity.GetActiveTasks(condition) 对已有条件索引返回 ReadOnlySpan。沿用本地单次查询、同一候选档内结算、提交后发布绝对值的既有职责。唯一新增计数约束为 [RecordManorTask](../../client/Assets/Scripts/Systems/Home/HomeVillageEntity.ManorTasks.cs) 写入前检查 FinishValue。AdvanceManor 可先结清多笔到期资源点，随后 ManorSystem.NotifyManor 才统一上报。原逻辑在 2/3 同批两笔时原始计数可越过上限，现仅在低于目标时加一。保留每笔实际资源和结算收据，无按任务 ID 特判。漂移检查结果 stale，未刷新基线。
- [DeliverManor 与 DispatchManorTeam](../../client/Assets/Scripts/Systems/Home/HomeVillageEntity.ManorPlunder.cs) 按实际胜方分账。ManorInvitations 校验资源点、支援目标、分享时间与过期，RecallManorTeam 移除本人助威并清空目标。结算移除原点。查看记录和确认弹窗无再发奖逻辑。[boundaries.py](manor/boundaries.py) 针对 24 个主线位置核原始条件和引导，提取生产数值写入片段，在独立标量和字典中测试 1、3、5 三类目标的所有合法起点及超额六次写入，均通过。记录在 client/Library/GameCLI/Joint5357/manor-boundary-6c2044cb/bounds.json。无玩家档、伪造战果或业务事件参与。真实 UI 证据另由 [live.py](manor/live.py) 调度产生。

## 历史轮次及复用范围

本批开工 PostgreSQL 回读共 87 张，80 张 done。053 blocked，050、059、042 均已 done，057 planned。053 是 057 的直接前置。下列历史均不消耗本次新增联合三轮，也不替代正式 114 派发后联验。

- [050 与 053 领地段](../manor-plunder-cheer/ROUNDS.md) 原 3 轮，追加 R4，收尾 R5、R6。R2 助威胜例，R4 空选、派出和召回，R6 真实离线败例为点 78 守方 67 失利，93 获 83041×26。均在 64224 正式派发前。
- [D-PRE 与 053](../mainline-preflight-mw053/ROUNDS.md) 共享 3/3。R1 遮挡及工具取证失败，R2 受助 39 胜、竞技场及重启通过，图纸和返回证据仍有缺口，R3 补回图纸、圣所返回。原生产程序集计数试验和单系统运行只支持机制结论。[历史收尾 R1](../mainline-history-closure/DELIVERY.md) 仍留末章待验。
- [052 尾段](../mainline-chapters-41-113/ROUNDS.md) R1、R2 后用户授权人工隔离前置 R3。第 113 章起点源自 417 个已领占位和 64220 零进度，之后五次真实采集和领取，止于 113。该历史检查点不证明自然连续通关。本批禁止修改上述进度、收据和激活基线。
- [057 前置九单](../mainline-final-prerequisites/ROUNDS.md) 共享 3/3，[037 与 040](../joint3740/ROUNDS.md) 1/3，[042 与 082](../joint4282/ROUNDS.md) 1/3，[083 与 030](../joint83030/ROUNDS.md) 2/3。保留历史失败和后续通过的范围，最终以本次 053 正式联验和 057 全部验收条件逐项结论为准。

## 输入 SHA256

|文件|摘要|
|---|---|
|tbchaptertask.json|BC4FF281EB2D22572E273B187BC342A8B8BB6DC8686E644716F4FF3A19946102|
|tbtask.json|7D53A8E02A33EF2CC97BEE2AB2CB8A26BA5208EDF107D114531F5B108624A4A7|
|tbguidetask.json|5C87361943F9BA492B45424995180B6D088758D601E1AF0C0700D44F87EDE5C4|
|tbfeatureunlock.json|2E3F27639A352290A2007D12C49B5AA8A05ACFF1F833A41225A2A7088C57F06E|
|main_fui.bytes|AF11117D9E7D9E92566AE7724989BBA9E5C92FED569CBD751DD3026526C6CF5D|
|TaskProxy.cs|F3EF4FF6F5A0A011F13215588B9E9E97BDDDDCE147FC52A9A186383B682CC2B9|
|UIMainView.cs|823B796D011A18CEA0F3964DC62076046DADBD00163E3B783C74B32448236BDF|
|UIChapterTaskView.cs|F7F98194B4CC86B43CC644B3E0FB5019F8DA2D7550947AA35E3594A320A64640|
