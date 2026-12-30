# MW-042 原作、历史阻塞与当前账本

2026-12-30 开发侧复核。数据库 MW-042 开工 blocked，定义 SHA256 652243c7220b7dedbd5c0255516ca894f48ee28899385c00e3e37938993557b5，前置 060、063。原 3/3、Focused 一次、Insets 专项、D-PRE、历史收尾和最终章前置联合 3/3 保留。这里只记录开发侧证据，不消耗本批独立验收轮次。正式窗口实测、独立结论及最终状态以联合交付为准。

## 本次实查

- [安装配置核对](verify.py)直接向原始提取表和 Excel 读取工具提供实际安装目录。SceneConfigExport/output 里的 Task、Language、CommonText 与当前安装件存在差异，未用其替代当前运行表。8 表及原英雄技能引用、10 步路径与后继、语言和展示图标通过。[哈希与数量](configuration.txt)包括 1053 队 5265 个位置、1914 英雄模板、22 属性、500 历史档、20 日周档、4 商品和 9 展示物。英雄模板的字段对照与 1053 队逐队战斗解算是两件事，后者复用[历史解算](../../arena-system/battle/README.md)。
- [日周档位](periods.csv)日、周分别无重叠、无缺口覆盖 1～1000。RepeatType 1 日、2 周。未上榜与 1001 名以后无档。第 1 名日发 70042×800，周发 81001×10 和 70042×1200。原 UIPvPArenaRewardView.OnClickTab 从 400000 + RepeatType × 1000 + 1 连续读 TbRank，Update 用服务端日周时刻与当前时刻显示倒计时。周一零点、每日零点、本地离线只补最近一期属于用户批准的本地规则。
- [历史档复算](history.py)重新核 MW052-R3-113/20261218-100904-685f45d3 的 protection、restoration、主备六份文件和 checkpoints/00021.json 与隔离原件逐字节哈希。[结果](history.txt)与[七场战报](history.csv)来自该档原件，未改动日期、战报或任务。按 ArenaBattleStatistics 的 formation → encounters → rounds → actions 结构读取，战报格式 6、数值规则 4。七场实存报告共 215 个动作，逐个核 attemptId、UID、非空动作、编队、积分、排名、胜负奖、首次跨档历史奖，累计 950 钻。61501 及 61502、61801、62401 各一张收据，后三项进度 1、4、7，状态 2。独立计数为空，64226 没有任务记录和奖励收据。
- [离线实跑](isolated.ps1)以 Mono 加载当前 Unity 编译程序集和安装表。只读取 Joint4282/original.json，在内存用 [ArenaLedger](ArenaLedger.cs)调用真实 AdvanceArena 和 SettleArena，未修改系统时间、未写入游戏存储。[执行及哈希](transactions.txt) 12 月 18 日周五 739967 → 12 月 30 日周三 739979。跨过 21、28 日，周一收据仅 402001=739977，日收据 401001=739979。代币 1825→3825，哨 99→109，票 10→10，购买 0、兑换空，修订 16→17。扣除两个余额和 day、periods、revision 比较整村完全一致。重新序列化恢复后同日拒绝，原七份战报各用新旧修订再次提交，14 次全拒，完整序列化结果不变。此项只证明生产账本，不能代替正式窗口自然登录。
- [任务矩阵](tasks.csv)全 15 项核来源枚举、目标、跳转和奖励。累计 126→25，独立 80→61。90211～90215 是其他行的配置事实，未据此声称当前活动发放这些任务。第 113 章止点不动，64226 正式派发、实打 3 次、领取与恢复归 MW-053。

## 原始条件和历史缺陷对应

以下路径以产品目录为根。时间码为历史独立人员签审的片内秒。抽查 12 月 16～18 日 R2、R3 三组、Focused 两组、Insets、JointArena-R2-guide、Joint057-dev 的原路径，restoration.json 仍在，capture.mp4 和 actions.jsonl 已不在这些位置。引用历史签审记录，不声称本次重新审阅旧片。原作自身缺竞技场实录，素材与时序依据见[原件和控制器](../../arena-system/independent/BASELINE.md)、[哈希及节点](../../arena-system/independent/original.json)。

|对应条件或退回项|原作方法与实际产品机制|复核依据及边界|
|---|---|---|
|1、4、6 开放和引导|UIPlayModeView.OnClickArena 从试炼第 0 行打开榜单，UIPvPRankView.OnClickChallengeBtn 打开对手。原 1039、1023 要求 61501。产品领取时同笔入首票并 StartArena，任务状态和村庄收据齐才可进入。1025003～12 主城→试炼首行→挑战→对手第五席→英雄前五张→出战。原 playerList 目标文字是 Prepare，实际挂在 Challenge。|[R2](../../arena-system/independent/R2.md) 锁定浮条、五档射线，1920、2400 和安全区实点，其余两档锁定只测几何。[R3](../../arena-system/FINAL-REVIEW.md) 14→15、领取门槛、双弹窗与十步。[D-PRE R2](../../mainline-preflight-mw053/REVIEW.md) guide 片 2 3.848～8.176 手指及动态卡点击，8.516～58.305 完整战斗，58.553 胜利、59.486 历史奖、61.428 回城，补 R3 胜场录像空档。|
|1、3 排名、列表刷新、编队|PvPArenaProxy.RequestRank、OpenChallengePrepareView 和 UIPvPArenaAdjustView.SetDefendTeam 对应 ReadArena、Match、SetArenaDefense。原服务器配对公式不可推定，批准固定机器人 Scope、UID=2³²+ID，本人 UID 0 同分优先，最近两强两弱加较弱末席，缺位按距离补。无真人、对端主动进攻和复仇。准备草稿和防守持久队伍分离，提交再次校验拥有、就绪、1～5 名且不重复。|[原 R1 六项退回与修复](../../arena-system/ROUNDS.md)含第五席、代码约定、非阻塞提示、回放、商店、失败反馈。R2 同分边界和五组积分隔离，R3 account 防守保存 139 后清空取消保留，购票、刷新、战前取消。当前七场战报不同守卫与五人编队复算见 history.csv。|
|2、3 购票、刷新和兑换|PvPArenaProxy.RequestBuyCount(Action<int>) 查次数，Action 另购。产品 BuyArenaTicket 每次 50 钻买 1，日购 10，余票上限 10。RefreshArena 扣 10 钻且必须产生新名单。ExchangeArena 5001～5004 分别 20、60、40、160 代币兑 83008×1、190004×1、190003×5、190002×5，日限 10、5、50、10。余量、价格、溢出、修订、pending 先校验。|R2 隔离不足、满额与售罄，R3 account 实点取消后换 83008，代币 30→10，物品 20→21，钻 420→370→360，余票 1。R3 加量后取消不算余额不足实购。Focused 修缺票叠字并核 50 钻购票。跨天按 max(10,已有票) 补，清购买和日限。此次历史档本来就已满且无购兑，不能以它证明非零清零，非零重置复用[R2 ledger 先购票和兑换后推进](../../arena-system/Ledger.cs)，另见[历史实日](../../mainline-final-prerequisites/DELIVERY.md)票 3→10，排名 209，401009 +300。|
|2、5、6 有效战斗、战败和防重|PvPArenaProxy.StartBattle 成功响应带 battleMeta 时 BattleMetaToData，再进战斗。批准只走真实解算，既不模拟服务端碾压，也不以加载失败快结。ChallengeArena 两次核禁战期和修订，ResolveArena 后在候选校验票、UID、递增序号、模式、守卫、attemptId 和非空编队。Settle 一次改分、奖励、计数、战报和 pending，FinishArena 只确认指定 pending。|R3 guide 首败 998、534 名、20 代币、190003×4，参与 1，Stop/Play 恢复后确认。R3 chapter 及 D-PRE R2 首胜 1030、443 名、30 代币、190003×6、58 钻。退出战前、请求拒绝、查看统计和回放不增加参与。旧修订以及重复交战报见 transactions.txt。|
|2、4 回放、遮罩与统计|UIPvPArenaRecordView 调 RequestViewVideo，ResultView.OnHide 触发升榜或退出，StatisticView.winCtrl 同战报决定颜色。UIArena.Play 在回放成功后才关列表，失败提示可重试。ArenaSystem.Open 核页面身份，关闭撤销加载。|[Focused](../../arena-system/independent/media-Focused.md) 败组片 2 4.180～9.089、胜组两入口修反色，购票遮字修复。[Insets](../../arena-system/independent/Insets.md) 创建后上 96 下 64，背景和全屏遮罩覆盖，四高 1920/2160/2340/2400，短长切换发现留白。[D-PRE R1 rank](../../mainline-preflight-mw053/acceptance.csv) account 片 2 3.213～12.386，重绑后 2340 至第 7、2400 至第 8。未人为破坏资源模拟缺包。|
|2、6 进程中断|战报持久化先于演出，重进读 pending 重播相同战报，回放不再走 SettleArena。|[历史收尾三进程](../../mainline-history-closure/arena/README.md) 2400 中断→104272 同场恢复确认→88056 回城未再弹，参与 1、票 9、1030 分和 94 收据稳定。覆盖编辑器中断，不外推发布包或支付写盘中断。|
|5、6 独立计数和活动|TaskCollectionEntity.GetActiveTasks 按条件返回稳定范围，ArenaSave.Settle 只对 AcceptsUnfilteredCount 且 active 的 PVPTimes 以具体任务键累计。VillageTaskObservations 回读累计或按键值。ObserveDaily 与 ObserveGrowthTrial 在同一候选写入，日任务检查本期，试炼检查有效开放窗。|[前置联合](../../mainline-final-prerequisites/REVIEW.md) 第 8 场实战票 −1，两活动各一次。[037](../../joint3740/daily/README.md) 80004 有效完成及领取，[040](../../joint3740/growth/README.md) 有效期内 25 次 ChallengeArena 和 FinishArena、90036～40 实领。跨周旧档已过试炼期限，不补计历史。|
|7 真实周界|ArenaSystem.OnReady 和 UIArena.Enter 调 ReadArena，PrepareArena 按本机日序推进。UIArena.Update 每秒检查跨期，Respond 关闭过期购买与兑换确认。AdvanceArena 用整周商比较，按旧排名一次发最近日、周两档，不逐周追补，未变更积分、编队、报告。|[历史隔离](../../mainline-final-prerequisites/raw/periods-final.log) 周日、周一、周二、跳周与回拨。本次生产程序集独立内存检查见上。正式窗口登录、重复打开、退 Play 与完整编辑器重启另见联合实测，不能由本表代签。|

## 参考工程和检查边界

源码漂移命令 python skills/oathx/references/development/index_sources.py 返回 stale，索引 560 个文件，保留原基线。实际复核 development 的 SystemScenarioProbe.LoginReady 以 UISystem.TryGetWidget 确认当前实例。目标包 com.oathx.widget.extension 的 TryGetWidget 逆序查存活页面，OpenWidget<T>(Action<T>, Transform) 的异步完成才可用，CloseWidget(Type[], Action, bool) 逐个进入 Type 重载撤销 loadingMap。产品 ArenaSystem.OnActive/OnDetive 成对管理 5 个监听和关页，异步准备回调复查当前实例。UIArena.LayoutBackgrounds 仅在安全区或高度变化时重绑，Update 只做几何和秒级检查。未改产品、配置、预制或框架。历史代码检查结果不能替代本批联合候选的代码和架构复检。

在本目录以 pwsh 运行 python -B -X utf8 verify.py、python -B -X utf8 history.py 和 ./isolated.ps1。后两项依赖主操作者通过 stage.py 固化的只读 original.json。离线执行日志和本次工具构建散列见 transactions.txt，历史样本和原生备份不进入仓库。
