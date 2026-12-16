# MW-042 竞技场配表与审计

2026-12-16 按产品目录执行。原表位于 research/config-study/tables，原方法以下均相对于 research/code-study/managed/decompiled/HotUpdate。源文件与本次配置初次安装的哈希见 [export.json](export.json)，独立验收以主交接冻结清单为准。

- 重建命令为 `python -X utf8 tools/arena-system/config/arena.py --build`。只重建 propArena.xlsx，并在缺行时为 propCommonText 添加 34 个动态文本（首轮 30，复验增加 4），为 propTask.TaskRewardDisplay 添加 190002。已存在的同 ID 不同值报错。未改任务、引导、章节后继。70041、70042、81001、83008、190003、190004 已有显示行。
- 官方安装由主操作者运行 `pwsh.exe -File tools/town/export-scene-config.ps1`。复查 `python -X utf8 tools/arena-system/config/arena.py --verify client/Library/SceneConfigExport/output` 通过。核对 8 表逐行逐字段、语言反查、生成的只读字段、技能与英雄引用、引导路径和后继。另逐文件比对安装目录 8 个 C# 与 8 个 bytes 和导表输出相同。未据此声称 Unity 已加载或实际参战。
- development 与本产品 GamePlugin.ReadConfigFiles/ TryGetExcelFields 使用资产名映射 Config 类型，按 IConfigData.GetName/GetData 写入 Excel 静态只读字典。产品要求所有字段到齐。沿用 e2cs.ExcelInfo.TryParseRowDataInfos 数字首列与第 4 行起数据，LanguageUtils.ConvertLanguageText 将中文换为语言键。漂移检查 stale 559，未刷新基线。

## 字段与引用

|表|实查与边界|
|---|---|
|ArenaRobot|tbrankpvprobot 1053 行，Scope 800 至 1200，每 5 分 13 队，共 81 档。每队 Heros 五个模板顺序保留，5265 次引用共 898 个不同模板，无缺失或同队重复英雄。Head、Body、Border 分别核 tbhead、tbbody、tbborder 的 4、11、4 个引用。1003 仅有特效 e_ui_yuanzhengtongshuai_1。|
|ArenaRobotHero 与 ArenaAttribute|tbrankpvprobothero 全 1914 行，含 1016 行未使用模板。Hero 引用 125 至 153 的 29 人，Lv 18 至 25，实际队伍 19 至 24，Star 1 至 3，Power 均 3000。原序保留 41118 对 AttributeID/AttributeValue。tbattribute 映射 22 种 TypeID，装备表单独缺 4102、4109、4110、4115、4735。核对 HeroGrowth、FightModel、HeroSkillMap 对应星级与 FightSkill。HeroResource.BattleReady 在这 29 人中仅 13 人开启，直接沿用玩家部署限制只剩 7 队。机器人模型装配与玩家可用性需分开验证。|
|ArenaHistoryReward|tbrankpvpreward 按 HistoryRank 1 至 500 连续。1 至 50 各 10 钻，51 至 500 各 1 钻，总额 950。Zombie/UIPvPArenaResultView.OnHide 仅在 historyUpRewards 非空时打开升榜页。跨档一次性发放为批准的本地规则。|
|ArenaRankReward|Zombie/UIPvPArenaRewardView.OnClickTab 取 tbrank 类型 4，RepeatType 1 日 2 周，各 10 档无重叠覆盖 1 至 1000。日奖 70042，周奖依次 81001、70042。Update 显示两种倒计时与结算前 10 分钟禁战，tblanguage Error_Message_627 对应此限制。|
|ArenaShop 与 ArenaItem|UIPvPRankView.OnClickShopBtn 进入 UIPvPArenaShopView，ShopType.PvP，tbshop 5001 至 5004 顺序。70042 支付 20/60/40/160，依次兑 83008×1、190004×1、190003×5、190002×5，日限 10/5/50/10。OnRenderGood 读 tbitem.Name，5002 应为藏品卷轴。9 个展示物保留 Icon、SmallIcon 原 URL，IconPath 取 TaskRewardDisplay 大图。|

## ArenaSetting 与服务器缺口

- UIPlayModeView.OnRenderItem 读 tbplaymode 0 行，奖励预览 83008、190002、190004。Trial 1039 和 Pvp 1023 均依赖 ChapterTask 61501，ShowPopup 为真。PlayerProxy.GetConditionDesc 读任务名 15-1。TaskProxy 状态 2 加入 FinishedChapterTasks，PlayerProxy.OnFeatureUnlockNotice 单独通知弹窗，客户端不能证明通知和奖励的服务器先后。原任务 61501 奖 70041×1，61712、61807、62312、62408 各 3。61502、62312 分别奖 70042×10、×5。
- UIPvPArenaChallengeView 与 BuyCountView 读 PvpRankChallengeStamina。70041 显示上限 10，70008×50 买 1，日购 10。PvpRankChallengeCount 是物品号，旧 PvpRankChallengeCost 的 DayNum、DayBuy 均为 10。PvpRankCountResponse.dayBuy 在购买页显示剩余，非正禁止，真实购买另发 PvpRankBuyCountRequest。PvpRankRefresCost 每次 70008×10。RefreshTime 999999、RefreshNum 0 无法证明自然回复。DailyResetTime=0。按已批准本地规则次日起零点补足、重置购买，周一零点周结，离线日周各补最近一期。
- PvPArenaProxy 将 uid 以 long 传递，RankChallengeMeta 的 score、winScore、combatPower、crush、robot 均由服务端回传。原客户端未查到 Scope 的服务端换算、PvpRankCrushPct 10000、PvpMatchConfig1 至 5 的 M/N/P 公式及单位。原三元组依次为 (0,5000,2500) 两组、(5000,0,2500) 两组、(10000,5000,2500)。ActualPvPBattleCount 5、ActualPvPBattlePoints 1070 及 PvpDamgeSuppress 0.035 缺消费依据。未据此推定匹配区间、真人门槛、伤害或秒胜。批准采用 Scope 固定分、首战上榜、UID 同分排序、就近两强两弱加较弱一席、全部实战。
- PvPInitialPoint 1000，VictoryBasePoints 30、DefeatBasePoints 2，系数 500、50 无公式，按批准规则仅取基础分。PVPVictoryRewards 70042×30 与 190003×6，PVPDefeatRewards 70042×20 与 190003×4。客户端实际显示 PvpRankChallengeResponse.challengeReward，离线以原表替代服务器返回。
- ArenaBattleController.WalkInMap 两队移动 2 秒后等待 1 秒，倍速 1.5。UIPvPArenaBattleView 使用 MaxRound 15 减去已进行大回合。FightRule 201001 仅引用现有 v4 数值规则，ActionGap 取 FightLane 1，禁止带入副本消耗与掉落。

## 任务和引导

tbchaptertask 对应 15-2、18-1、24-1、114-6 的 61502、61801、62401、64226，前 3 项 CumulativePVPTimes 126 目标 1/4/7，最后 PVPTimes 80 目标 3，后者按激活基线。另见非章节 80004、90036 至 90040、90211 至 90215，不据此开放其他活动。

tbguidetask 1025003 至 1025012 均为 Weak、NeedSave=false、条件 true、失败后继 0，按序递增至最后 -1。GuideManager.GuideFinger 先定位，再按 0.1 秒最多 10 次等挂点，缺失中断。前三步为主城 Tabs/2、试炼 list/0/enterBtn、排行榜 challengeBtn。1025006 配置写 PreparePage/playerList/4/challengeBtn，实际由 UIPvPArenaChallengeView.OnRenderPlayerList 创建。1025007 至 1025011 为 PreparePage/heroList/0 至 4，最后为 PreparePage/challengeBtn。导表核原路径，动态挂点和实际点击另验。
