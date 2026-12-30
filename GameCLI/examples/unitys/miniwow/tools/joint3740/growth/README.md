# MW-040 活动 5 开发自测

2026-12-30，北京时间 16:28 起。本文仅记录开发者业务复核。正式验收、窗体录制与任务数据库写入均由主线统一调度。数据库 --get MW-040 开工时为 blocked，保留旧轮次。证据路径相对 examples/unitys/miniwow。

## 原始合同与实现

- 原作 research/code-study/managed/decompiled/HotUpdate/Zombie 下 UITaskActivityView.OnShow 请求活动 5 初始数据，SelectDay、SelectTaskTab 优先最新有待领的日和组。OnClickDayTab 对未开放日只聚合配置。OnClickGoBtn 保留原 JumpType。OnClickGetBtn 发送单项 Backpack。TaskProxy.TaskReceiveRequest 成功回包才发 ReceiveActivityTaskRewards。UIActivityScoreView 独立绑定两条奖励轨道，ActivityProxy.RequestTrialOfGrowthReceive 以 progressID 和 highReward 区分。
- [原版与运行表比较](../../mw080/check_business.py) 逐项比较 tbtask、tbtaskorientedactivity、解锁、Excel、枚举、正式导出。运行 python -B tools/growth-trial/config/configure.py --verify client/Assets/Data/Jsons/Excels 另核五表 1/5/15/5/13、59 步引导。第 113 章后继仍为 0。61422 成功奖励事务 StartGrowthTrial 加入一期，要求村庄与章节双收据。主线 61423 通过 VillageTaskObservations.ReportProgress 读取有效单项收据数，普通阶段、充值档、开页、重复都不增加该数。实际主线证据见 [联合独立复核](../../mainline-final-prerequisites/REVIEW.md) 的 071511 和 [前序交付](../../mainline-final-prerequisites/DELIVERY.md)。
- [逐项矩阵](matrix.csv) 的原作条件、参数、目标、奖励、导航、来源来自原表和 [消费者记录](../../growth-trial/config/consumers.csv)。最后六列为本次同档 121 分的独立复算值、生产截断值、状态、收据来源、其他分档额外收据及领地跳转差异。62 项已收，23 项处于未满足且拒绝状态，覆盖 85 项、15 组；并未声称每项都正向领取。附加分档另列。已领取状态优先。塔只核指定楼层 victories，历史档 175 层仅有 1～71、145、175 的实胜记录，不用最高层反推漏层，不补写战果。积分 83001 只随实际收据入账。
- 计数来源分别为 Visit、RecruitEntity.Call、CommitHero、RecordRandomAssembly、SettleArena、RecordManorGather 和抢夺实际结算。状态来源为 TowerProgressFor、StatueProgressFor、各部位强化等级、领地等级、最高佣兵等级、RelicDrawSave.CountOwned、BlacksmithEntity.CountEquippedHeroes。按英雄身份去重，装备槽精确匹配，藏品品质精确匹配，藏品等级取不低于门槛。参见 [藏品自测](../../relic-system/closeout/trial/README.md)、[领地和末端业务](../../mw080/BUSINESS.md)、[导航原作](../../mw080/SOURCE.md)、[实点](../../mw080/DELIVERY.md) 及 [末端](../../mw080/TERMINALS.md)。90050 前往升品，达标看装配。90065 标签命中与升星分开。90081 按业务键定位名册。90032～35 保留 9004001，按用户确认进 Manor 后在 9004003 找不到 TurfWar 正常退出。
- [批准差异](../../growth-trial/DELIVERY.md) 延用 61422 起本地日、7 天不循环、仅实际访问日累计、无认证支付全部拒绝、到期只封存实际达标待领明细。原作服务端判定未提供。当前 FirstRechargeSystem 仅本地开发奖励，不形成支付资格，GrowthTrialSnapshot.highScore 恒为 0。未见真实支付或邮件投递消费者。五项额外轨只有未购拒绝证据，不宣称付费正向或邮件已发。主入口原 61206 和本地产生活动的 61422 分开记录。英雄直达列表及佣兵定位沿用既有交付差异。

## 变更与回归

漂移检查返回 stale，560 文件，未更新全局基线。参考 development 的 SevenDayLoginSystem.OnActive/OnDetive 订阅与释放，使用目标 XEntityManager.QueryEntity 的类型注册键、UISystem.OpenWidget<T>(Action<T>, Transform)、TryGetWidget<T>(out T)、CloseWidget(Type[], Action, bool)。原版登录样例的静态销毁状态未引入。沿用已有 GrowthTrialSystem.Refresh、WatchCalendar 和退出清理。无预制、配置或分包修改。

原 HomeVillageChanged 即使来自无关库存也重建全部试炼状态，每次响应最多六次扫描圣印全配置。现由 HomeVillageEntity.GrowthTrialChanged 比较已提交的写时复制域、修订号、日期、双门槛、积分与配置，过滤输入不变的通知。用户打开、领取和日期切换仍强制按权威数据校验。参考同模块 HomeVillageEntity.RelicAttributes 的 ConditionalWeakTable，以圣印配置实例为键索引初始部位，一次响应只取一次实际最低等级，缺少部位按原始 1 级。notify 验证无关 70043 补给不重建，强化只触发一次，缺部位拒绝。statue 验证五部位 30 级时 90026～31 实际到账。

## 真实账本

[运行号](runs.json) 是 client/Library/GameCLI/TrialBusiness 下的独立子目录，各有 branch/miniwow.db、input.json、source.json、copy.json、hashes.json、阶段日志、前后完整聚合与状态。[摘要](summary.json) 含库、日志、程序集 SHA256。复算 python -X utf8 -B tools/joint3740/growth/verify.py 检查 SQLite 完整性、复制前后逐字段、所有收据、库存积分及 85 行实际条件。日志断言数含重复前置。

[脚本](Run.ps1) 调用 [隔离复制](stage.py) 及 [业务入口](Checks.cs)。沿用 MW080/079 注册与配置工具，业务由生产 MINIWOW_OFFLINE 程序集执行。基档为 RelicSystem/trial-d76a9beea7b84eb194ac7a72a18f48bf/milestones，SHA256 da5dc0808296527694eca1275a405701b522a393321a520a3214a6dc11143441，来源与已核辅助详见藏品自测。55 分、29 项、已收 301～303 的 31156 各 30/50/80。资源仅用 CreditGmBalance，每笔原值及增量见日志 GM 行，无任务、战果或得分改写。

|阶段|实际结果|
|---|---|
|land|领地 2→5，佣兵 1→30，领取 90033～35、90081～86，73 分。low 拒绝 304、305。|
|statue|实际扫荡 49 批各十次，选 5 部位高阶圣印逐件穿戴，再强化，90026～31、90050～52，91 分。|
|arena|ChallengeArena 和 FinishArena 实际执行 25 次，90036～40，101 分。|
|recruit|140 次常规招募，逐次确认新英雄和领取回执，累计 150，90060～64，111 分。|
|gather|第 6 区实际发现，BattleEntryEntity.Gather、RecordAssembly、CancelRandomAssembly 各 146 次。每次新 attempt 扣号角，退出不退费，重复旧 attempt 拒绝。历史 4 次增至 150，90076～80，121 分。仅计付费集结，无胜利主张。|
|boxes、reopen|无支付、错误周期、未达标或已领请求均拒绝。304、305 分别实收 31156 ×100、×120，积分仍 121，主线观察仍 62，重开进程存档完全一致。|
|interruption、boxes-retry、reopen-retry|隔离 SQLite 连接 TEMP 触发器中断 304 的试炼收据写入，库存与试炼聚合完整回滚，释放后新进程实收两档，再重开无重发。|
|last、expired、sealed|第 5 日从 739975/739979 平移至 739973/739977，真实 Visit 更新 lastLogin 后再移至 739972/739978。逐字段见 changes.json、shifted.json。第 7 日开放 85 行，第 8 日两轨全拒，仅封存 304、305，库存不变，重开一致。前 4 日复核 MW080Business/32a13c1d3360474c8fa65fa834ca898b 的 day1～4-initial，第 1～5 日精确 25/40/54/68/85 行。|

-base 分支为改动前首次全链，同档 121 分交主线独立复制。无后缀的 land 至 reopen 为改动后离线全链。-test 为改动后专项。仅将 internal 方法顺序移至 public 之后再编译，-retry 复核领奖与重启。首次招募工具 ec0b9abc72e44ceea1b93b8af07295c5 未先确认新英雄，第 4 次中止；更新工具后从原父档重跑。首次采集工具 6a3a850c28f64fa8808b7ae5867688a8 选到超出等待上限的点位，派遣后停在测试超时判断，未据此计数。

## 补充分档与结束核对

- harvest 从 gather-base 的副本走真实派遣、到期结算，按资源速率选择点位，7 批等待值合计 487185 毫秒，未改时钟或在途时间。采集 12、抢夺 10，分别领取 90018、90056，积分 125。各批请求与回执在 harvest-batchN-requests.json、harvest-batchN-result.json。
- tower 从 gather 的副本沿原有上阵逐层执行 SetTowerTeam、FinishTower。10176 至 10300 全部新增胜利，共 125 条，实收 90014～17，积分 125。tier 再用其副本真实穿戴 20408、10406、30406、40406、50408，实收 90053、90054，积分 129。初次工具 272cb35101e44ceb8efba950d854cb28 优先更高阶而选到较低品质 50504，GM 拒绝 70044 补给。改用实际已有的 50408，在原父档重跑，不改背包。
- 分档累计 70 个不同任务实收，15 类条件各有正向实领。剩余 15 项为 90009～13 的既往缺层、90019～25 采集及 90057～59 抢夺高门槛，只核当前真实进度、拒绝、原表和相同生产机制。未将多档积分相加。
- 16:45:48 复算通过，85 行、3654 条日志断言（含各分支重复启动和前置），第 1～5 日状态与值的键集逐日一致。开发核查约 18 分钟，不占正式验收轮次。
- 仅创建离线程序集 D:\sv_client\game-cli\GameCLI\examples\unitys\miniwow\client\Library\MW-DB-20261222\GrowthProjection20261230 与同级 TrialOrder20261230。前者为有业务变更的版本，后者为调整方法顺序的版本，使用 tools/sqlite-save/compile.ps1 -Variant TrialOrder20261230 可重建。Run.ps1 -Mode land 从已验证原档起步，后续用 -Parent 上一次的运行号及 -Mode 指定阶段。真实日历、随机掉落和敌方选择可影响重跑，按本次库与日志复核。
- 无独立 Unity 项目或性能构建。新生成证据仍在待验期，保留用于验收。未操作 Unity、任务库写入或真实玩家命名空间。D 盘检查结束约 89 GiB 可用，未清理未满 48 小时的证据，项目级清理由主 Agent 统一负责。
