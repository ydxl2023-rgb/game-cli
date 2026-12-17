# MW-049 战役事务与原版边界

2026-12-17。工程基线 0d62b467。参考目录为 research/code-study/managed/decompiled/HotUpdate 下的 Zombie 和 zfoocs。资料属于随工程提供的客户端、协议及本地配置。没有原服。依据见 [500 关表](tables/README.md)、[战斗实现](BATTLE.md) 和 [页面](ui/UI.md)。

## 离线决定

用户确认单人队长带至多五名自己的英雄，其他玩家席位保持空白。队长自己同意或取消，确认时限按表 30000 毫秒，过期结束等待。离线不邀请、分享、加入或生成队友，不开协助奖励和排行。用户确认根据关卡战力配置敌方波次，经本地英雄战斗结算，20 回合内达到原定击杀数即胜，不降单人目标，不收额外费用，不扣主城生命。

|原方法及协议|产品中的消费和恢复|
|---|---|
|UIManorMainView.OnShow、RefreshWarLevel、OnClickWarLevelBtn|本地只有从世界进入的本人领地。使用原场景 WarPoint，根坐标 (0,-3.48,0)，沿用 ManorScene 的正交比例。访问他人时的 VisitManorLevelID 与本地无关。战役按钮不依赖秘境或任务派发。|
|ManorWarProxy.InitManorWar、GetLevelState、UIManorWarLevelMainView.OnShow|CampaignSave.victories 逐关保留首次胜利编号，claimed 独立记领奖。取配置中首个未胜关，全部完成时停在末关，已过关不再发起。列表上限、定位和红点按状态投影。领地升级 BossLevelLimit 查询同一胜利集合。|
|CreateOrRequestTeamInfo、ChallengeLevelTeamInfoRequest、ChallengeLevelCreateTeamRequest、TeamQuit|Party 生成或沿用本地队伍编号，退出保留编队。原队长踢人、换位、转发、协助通知在没有成员的产品中不产生业务结果。|
|ManorBattleHeroRequest、ManorBattleSetHeroRequest、UIManorWarLevelAdjustView|独立草稿，首次无战役编队时由玩家选择，空阵容不能保存。每次提交校验人数、唯一身份、实际归属、存活及资源。复用 HeroCard 和 BlacksmithEntity 的当前属性，战前另查主城是否有人上阵。|
|ManorBattleChallengeRequest、ChallengeConfirmNotice、ManorBattleChallengeConfirmRequest|本地先存截止时间，再显示确认。取消及过期只解除等待，队伍可再用。重启时领地时钟清过期等待。倒计时按 UTC 截止值显示，日切不重置战役或临时背包。|
|OnManorBattleChallengeFinishNotice、FinishManorWarBattleTeam、FinishManorWarBattle、QuitManorWarBattle|确认后只计算一次。先持久化压缩战报和 pending，播放结束或跳过才用同编号冻结结果推进、加人口、清 pending，成功提交后再通知任务。中断重进战役读取原件。关闭页面时释放房间和控件。|
|GetLevelAwardRequest、ManorBattleRewardRequest|胜利后可单独领奖，领奖标记、背包、自动转为工人的奖励在同一候选提交。主线手领奖另走原 TaskEntity.Claim 及收据恢复。|
|ManorBattleMsgListRequest、ManorBattleChallengeVideoRequest|保留最近 30 份压缩战报，过期编号拒绝。回放只解压，历史结果不再次提交。倍速是显示偏好。|

## 62811 与旧档

原表及安装字段逐项比对见 [chapter.py](chapter.py) 和 [conditions.csv](conditions.csv)。只改第 28 章 TaskIDs 末尾，NextChapterID 为 0，62812 至 62815 留在原定义中。RestoreSnapshot 按正式章节顺序取已有实例或新建缺项，保存的 progress、status、forgeBaseline、forgeCarry、对话和奖励不重置。InstallTasks 仍经 AdvanceCompletedChapter 和 DispatchCapabilities。未完成、待领和已领旧档的核查范围以独立记录为准。

1060001 ShowMain → 1060002 WorldBtn → 1060003 Wait(0.8) → 1060004 warLevelBtn → 1060005 首关 challengeBtn → 1060006 队伍 challengeBtn。SyncClick.UnSync 会清空按钮监听，TaskGuideTarget.BindKey 在复用同一键时只重新挂接点击观察，保留当前手指。战役请求经 GameUISender.Post 排队，保留点击页、业务 ID 与 revision。显示目标由 TaskGuideTarget 检查首射线，取消沿用 TaskFingerAction。

VillageTaskObservations.ReportProgress 重读 CampaignCompleteStage 的 OneParamCondition.Param1 所指定的胜利收据，值为 0 或 1。任务、采集到账、秘境层数和战役奖励各用独立条件。首关 70062×5、70064×1、70008×4 入正式库存。主线 70001×10 手领，秘境在途物品不参与计算。

## 参考机制

development 的 GamePlugin.ReadConfigFiles 和 TryGetExcelFields 以配置资源和生成类型加载，沿用目标 e2cs。MailEntity.CheckClaim / Claim 先检查再记领取。产品沿用 HomeVillageEntity.ActivityCandidate 和 Commit 保存经济与领奖副本，沿用 ArenaRecord 压缩与 VillageResolver 隔离历史载荷。Task 与村庄保留现有独立存档和收据补认机制。目标 UISystem.OpenWidget、TryGetWidget 和 CloseWidget 使用框架 loadingMap 取消加载，ManorSystem.OnDetive 和 HomeSessionClosing 释放战役页。共享源码漂移检查为 stale，未改基线。
