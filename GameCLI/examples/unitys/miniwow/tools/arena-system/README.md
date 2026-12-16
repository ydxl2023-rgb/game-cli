# MW-042 本地竞技场

**最新状态**　[第三轮](FINAL-REVIEW.md)后用户追加的一次[定向复验](ROUNDS.md)已结束。统计胜负与购票遮挡已修复并通过。随后单独修复的[长屏安全区](independent/media-Insets.md)已通过背景和遮罩检查。运行中由短屏切至长屏时榜单有留白，整体仍未通过。

**后续更新**　用户已批准接通至 15-2。当前入口、存档和实战验证见 [ACCESS.md](ACCESS.md)。下文第 14 章止点为原 R1、R2 冻结时状态。

本目录以 Miniwow 产品路径为基准。[轮次和证据](ROUNDS.md)统一计数。[原作独立基准](independent/BASELINE.md)与[哈希及节点](independent/original.json)由验收方建立。开发依据分别保存在[配置](config/README.md)、[界面](ui/README.md)、[战斗](battle/README.md)。原始竞技场录像缺失，原版动态参考来自客户端方法、FairyGUI 转场、Spine 动作和粒子资源。登录及主城样片只能证明实拍范围。

## 注册和原请求映射

沿用 development 的配置加载和系统激活方式。GamePlugin 的 ReadConfigFiles、TryGetExcelFields 依资产名填入 Config.Excel，MasterSystem 既有 RequestActivation 开启 propFunctionSystem 10019。HomeFeature 中 1039/1023 都需要 61501，沿原解锁弹窗队列使用 Function_7/26。HomeEntry 404 由 HomeEntity.RequestEntry 校验，ArenaSystem 订阅进入、主城就绪、退出和界面请求。使用 UISystem.OpenWidget 回调、TryGetWidget 当前实例确认、CloseWidget 即时关闭和 HomeFacilityPresentationChanged 释放输入。参考工程漂移检查 stale，559 个文件中 196 项变化，沿实际目标实现核重载，未刷新基线。

|原请求及返回|产品处理|
|---|---|
|TaskProxy、PlayerProxy、PlayMode|达成后仍锁定。领取时将 70041×1 和 StartArena 的日期、积分、对手一起写入原村庄任务收据。仅 HasTaskReceipt 且 IsClaimed 才能打开。|
|RequestRankAndPoints、RequestRank、ViewPlayer|ReadArena 返回快照。机器人 UID 为 2³² 加配置 ID，自身键 0，同分 UID 升序。榜单查防守，挑战信息对机器人提示限制。|
|OpenChallengeListView、RefreshChallengeList|Match 按分差就近取两强、三弱，末位较弱。缺位就近补齐，新名单优先排除上一组。手续费 10 钻，版本冲突不扣。|
|RequestBuyCount 两个重载、ShopBuy|查询读已购和上限，提交分别经 BuyArenaTicket 和 ExchangeArena，检查余量、价格、余额和版本。详见配表。|
|OpenChallengePrepareView、SetDefendTeam|临时编队与已保存攻防分离。校验 1 至 5 名非重复、拥有且战斗就绪的英雄。防守独立提交，进攻随有效战报保存。|
|StartBattle、BattleMetaToData|ChallengeArena 校验期次、禁战、当前 UID 和凭证，调用 ResolveArena。有效报告按 arena:参与序号 校验模式、对手和非空编队。原缺 meta 快结分支不启用。|
|QuitBattle、RequestViewVideo|生成 v4 报告后结算，pending 指向待展示收据。FinishArena 只核销当前结果，重启未确认时从已存报告重播。回放、统计不走结算。|

## 批准差异与持久化

两组本地规则均获用户确认。原机器人 Scope 固定，初值 1000，首战前未上榜。胜 +30、败 −2，全部实战。没有真人账号或外部服务。原表无法推出的系数与碾压参数不套用。满血入场及回合上限的处理详见战斗记录。

HomeVillageSave.arena 允许缺省。旧档只有双收据齐全时才惰性建当日记录，不追补票、历史奖励或胜场。活动候选保留压缩战报，业务提交使用村庄现有 Commit。一次事务扣 1 票，给胜负奖、首跨各历史档，改分、排名、最佳名次、统计、对手、任务观察和待展示标记。有效战败也计入，取消、无效、重复及回放不计。次日本地零点补足 10 张并重置购买和对应商品次数，每日最后 600 秒禁战。离线日、周各补最近一期，周界为周一，本地日期回退拒绝新交易。日周仅按实际名次档发奖。

## 任务与引导核对

VillageTaskObservations 按条件类型取 ArenaProgressFor，沿原 TaskSystem 收据恢复。下列 ID 仅用于查表及验证。业务自然实点全部待验。

|章节项|任务|条件|目标与观察|
|---|---|---|---|
|15-2|61502|126 CumulativePVPTimes|生涯 1|
|18-1|61801|126|生涯 4|
|24-1|62401|126|生涯 7|
|114-6|64226|80 PVPTimes|激活后新增 3，已发生的 7 次不抵扣|

|弱引导|原表目标|实际对象|
|---|---|---|
|1025003|Main/MainPage/Tabs/2|主城 Entry404|
|1025004|PlayMode/PlayModePage/list/0/enterBtn|试炼首行|
|1025005|PvPArena/PvPRankPage/challengeBtn|排行榜挑战|
|1025006|PvPArena/PvPArenaPreparePage/playerList/4/challengeBtn|挑战页第 5 名|
|1025007|同 PreparePage/heroList/0|当前排序第 1 张|
|1025008|heroList/1|第 2 张|
|1025009|heroList/2|第 3 张|
|1025010|heroList/3|第 4 张|
|1025011|heroList/4|第 5 张|
|1025012|PreparePage/challengeBtn|提交出战|

逐步后继直到 -1。由 TaskGuideTarget、TaskFingerAction 和动态卡片 BindKey 接收。需在开放后实际检查遮罩、等待、换页取消、筛选滚动、重复引导下阵、输入恢复与销毁。

## 自然联验清单

14 章 NextChapterID 仍为 0。MW-055 自然接通后，在 MW-042 核 61501 达成与领取、两处解锁弹窗和凭证，再从试炼首行检查榜单、攻防编队、刷新购买和兑换。用两组以上合法参数实战胜负，核余额不足、重复、过期、取消、中断、退出、加载失败、动作倍速、统计和回放。核全进程重启、跨日周结和历史奖、十步引导与上述四项任务。覆盖多分辨率与安全区，保留各段原片时间和双镜像恢复。MW-053 只承接竞技场观察，不签整单。
