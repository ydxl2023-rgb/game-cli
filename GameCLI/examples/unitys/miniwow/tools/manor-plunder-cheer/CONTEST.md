# MW-050 和 MW-053 争夺事务

2026-12-17，基线 c92cb75a。此处记录实现约定与开发自测，独立验收和真实接续另计。

## 原始依据与本地决定

原始客户端位于 research/code-study/managed/decompiled/HotUpdate 下。以下方法位于 Zombie，相应数据包位于 zfoocs。tb 表均取 research/config-study/tables。客户端下发状态只能证明字段和界面行为，无法证明服务器用过本地匹配、定速或分账算法。

|依据|消费与差异|
|---|---|
|UIManorLootView.RefreshNeighbor、RefreshEnemy、OnClickTopBtn、OnClickRefreshBtn，ManorProxy.RequestLootList、RequestStarEnemy，ManorSearchResponse|以 UID 访问，邻居保留生成顺序，仇人按置顶、最近来袭降序，置顶上限 3。原端只比较 freeRefreshTime 和当前毫秒，产品按 SearchTimes 300000 毫秒作刷新间隔，EnemyExpired 259200000 毫秒后取消仇人资格。|
|ManorProxy.RequestSetWorkersTest、RequestCarryResource，ManorEndTimeRequest、ManorCollectRequest、ManorLootRequest，UIManorResWorkerView.OnHalfSecond、OnSecond|预估只改脱离存档的副本，确认重验 revision、领主、点位实例、工人身份与卡数。本人 UID 为 1。个人领地的旧接口保留 revision 和 index，外领必须携带具体实例。原端 speed/10000 正向朝 10000，产品沿用旧采集每秒距离，正向朝零，负向朝 10000。|
|UIManorResDetailView.OnClickCollect、OnClickInsertBtn、OnClickKickBtn，UIManorPowerCardView.OnClickAddBtn，ManorProxy.BuyShopCard，ShopProxy.RequestBuyShopGoods|每名攻击者对同一领主至多抢一处。tbglobal.DiamondId 和 tbshop 13005、13006、13007 确认 70008 分别花 60、45、30 买一张 83024 踢飞、83025 插队、83023 战力卡。买卡独立入库，实际使用再扣。已付卡不因退出或召回返还。战力卡每张加基础战力 10%，合计最多 5 张。|
|ManorProxy.CreateCollectHelpShare、ParseCollectShareData、RequestHelpInfo、OpenCollectHelpPage、RequestHelpDetailData、RequestHelpResource，UIManorCollectHelpView.OnShow、JumpToHelp，ManorHelpJoinRequest|原分享载荷有 playerId、resId、helpTarget、playerName、shareTime。用户批准双向本地邀请，不接账号、首付门槛、微信或外发。按本地领主 UID 生成展示名，不信任外来姓名。内部类型化邀请直接承载四个长整型字段，不生成微信 URL。打开、确认与提交复查有效期及参与者。|
|UIManorWorkerInfoView.GetWorkerHelpCombatPower，UIManorCollectHelpBubble.Refresh，tbitem 83024、83025|仅能派一名空闲佣兵，贡献 ceil(战力 × 1.5)。原气泡显示 HelpCombatPower 战力门槛，物品说明写 5 人，本次按用户选定 5 人激活进攻方保护。每方至多 50 人。秒级保护和 10 秒剩余门槛按全局表执行。|
|UIManorResDetailView 的 ResourceLimitLevel、NoDiffYieldTypes，tbmanorglobal.RobLowDecay 和 RobHighBonus|按攻击者所在等级同类资源 MaxLv 减点位 Level，缺类型视为 0。两种例外不改产量。差值不大于 −6 加 10%，6～10、11～15、16 以上依次减 15%、40%、70%，其他不变。|
|tbtask 62908、64223、64224，HomeVillageEntity.ManorTasks|只消费 Active 且形状 EmptyCondition 的对应成功事件。抢夺仅本人攻击获胜，助威仅本人仍有助威工人且真实受助方获胜。普通采集、防守运回本人点位计采集，胜败未决、战役、分享或预估不会产生抢夺或助威胜利。未派发第 114 章。|

用户批准本地独立领主、进入后可反抢、离线不新发动、双方战力差推进、平局停止、胜者取点、衰减销毁、加成系统补足、助威无分成、日切保留在途。以下缺少原服务器证据的细节为实现取值，供核对。

- 领地 2 级后实进或首次查询才建关系。三个位置按 StrangerFirst、Second、Third 对本人等级做闭区间抽样，限制在合法等级。优先复用未出现在上一轮的匹配领主，将 StrangerRange 8 解释为候选池补充目标，缺符合等级的候选时允许扩充。UID、资源实例、工人实例共享单调分配器。每名新领主按默认模板及天赋范围建初始人数，等级取领地等级和允许上限较小者。资源走已有权重和补点机制。
- 每次交互进入或搜索，若无本人领地来袭且冷却结束，可随机由一名邻居派一个空闲工人攻击。冷却沿用 SearchTimes。ResProtect 1 解释为不发起会使无攻击点少于一个的新抢夺。玩家进攻时领主可派一个闲置守卫。两位本地领主之间还可按空闲人数和点位容量随机派工，向玩家发起真实邀请。助威一小时或争夺结束失效，提交后本次邀请作废，召回不会重开旧邀请。玩家发起邀请时按独立领主列表向一名符合条件且有空闲工人的本地领主求援。不会预填获胜或邀请同意记录。
- 派遣或队伍变化时先冻结旧进度。有效战力取基础战力加向下取整的卡片增益及助威贡献，再乘该阵营的疲劳倍率。双方差值 × 60 ÷ SpeedWeight，绝对速度限 SpeedMin 至 SpeedMax，平局速度和截止都为零。每方按实际参战身份在结束时累加疲劳，日切清疲劳，不回算现存速度。踢飞保护 180 秒。插队保护 30 秒，剩余不超过 InsertNoProtectTime 180 秒时不增加保护，平局没有截止。warUid 和 warEndTime 仅见通知覆盖，没有查到启用独立挑战的对应页面动作，未引入普通战斗。
- 初始数量在第一次提交时按原掉落范围固定，旧档老队列最晚在结算时补抽。预估不抽奖、不占用。召回保留位置，释放本人及随队助威，仍有对方工人则按其方向继续。刷新保留双方在途、平局与保护点。进攻一方获胜时数量乘表内万分比后向下取整，最少一件。守方获胜不修正。点移除后剩余为零，败方及助威者实得零。初始量 + 系统补足 = 胜者实得 + 衰减损失。不会扣已入库物品。

## 持久化和恢复

开发参考 MailEntity.CheckClaim、Claim 与 GetReceipts 的校验、领取和副本，实核目标 XEntityManager.QueryEntity 和 TryGetEntity 的不同失败契约。源码漂移检查为 stale，未刷新共享基线。继续使用 Miniwow 的 ActivityCandidate、Commit 及既有 JSON 村庄键，保留战役不可变记录与秘境空间。旧档无 rivals、neighborIds、results 时默认空集合，本人点位 owner 默认 1，既有工人和已承诺的截止保留。解雇确认改看全域工人，实际解雇同步召回并重算进度。

绝对时钟由 ManorSystem.UpdateManor 和 OnRequest 推进。先按截止、资源实例升序处理到期及补点，再校验旧指令；回拨拒绝。离线只恢复旧队列、补点和日界，不立新争夺。资源、占用释放、疲劳、物品结算、任务 activeCounts 和按 revision 编号的收据一起写入。普通采集保留 Delivery 收据。ContestResult 各段依次为资源实例、截止毫秒、领主、攻击者、胜者、本人受助目标、物品、初始、实得、损失和额外补足。results 保留最近 RecordMax 条与本人相关的争夺，物品收据不随列表淘汰。原任务键仍靠提交后重投绝对量恢复，不声称跨键原子写入。

## R2 结算补充

原 UIManorPowerCardView 确认只返回待用量，沿用 UIManorResWorkerView 最终确认才提交。取消队伍调整保留独立买卡入库，不消耗选中的卡。展示原始工人战力、总助威战力、加成比例和应用疲劳倍率后的总力量。例如工人 174，一张战力卡增加 17，助威 0，120% 档显示 229，运动仍使用未截断的百分单位。新增 grants 按 itemId、ratio 保存已到账待展示量。同物异倍率分别展示，旧档只有 rewards 时按中性比例回填。确认同时清空两种投影，不再发奖。旧单独使用战力卡命令已移除。
