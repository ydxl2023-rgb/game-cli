# MW-037 与 MW-040 联合收尾

2026-12-30，北京时间，基线 f6f76806e。两单原验收条件与历史已从 PostgreSQL 回读至 client/Library/GameCLI/Joint3740，下文称本机证据根。正式结论见[轮次](ROUNDS.md)和[独立复核](ACCEPTANCE-R1.md)。保留 113 章末尾 0，未派发 114。未改藏品和领地。

## 原依据、业务和差异

- [每日 11 项及两池、原方法、真实交易和门槛](daily/README.md)。原 UIDailyTaskType2View.SetBoxes 和 RemoveBoxEffects 分别在 Effect0、Effect1 挂载和释放。cache106 取得两组原资源后，按 DailyRewardBox 原节点恢复前后两层。编辑器回读 6 个绑定和 9 个非根发射器，实例关停时由 BuildingUpgradeEffect.OnDisable 释放。原 80011 不跳转。核对 61316 收据及 DailyTaskSystem.OnLoaded → Observe，只有同一实例帧末 Presented 才上报 OpenSystem(1)。[既有独立证据](../mainline-final-prerequisites/REVIEW.md) 064517、065918 核 61431 和 81001×3。首日 7 行两箱、次日起 11 行三箱，离线 8 档 16 进程 200 断言含跨日、旧档、拒重和真实消费者。
- [活动 5 的 85 项逐行矩阵](growth/matrix.csv)与[五日、15 组、七日期限及实际收据](growth/README.md)。原 UITaskActivityView.OnClickGetBtn 与 ActivityProxy.RequestTrialOfGrowthReceive 分开处理任务和阶段。61422 激活及 61423 实领见前置 071511。仅成功任务收据数进入主线。55 分原档来自 [079](../relic-system/closeout/ACCEPTANCE-C1.md)，普通 301～303 实收 31156 各 30、50、80。真实领地、佣兵、圣印、竞技、招募、集结依次达 73、91、101、111、121 分。扣道具集结后退出不计胜利。五档未购全拒，失败回滚，截止只封存达标未领。跨档 70 行正向实领、15 类条件均有实收。其余 90009～13、90019～25、90057～59 核真实进度与拒绝，按相同机制代表验收，未逐项实领。
- [历史批准本地规则](../growth-trial/DELIVERY.md)限定本地日期、支付资格及等待邮件的封存。没有认证支付正向流程或实际邮件投递。未把开发首充当权益。领地保留原链，WorldBtn 后手动操作，缺少的 TurfWar 目标超时退出。见 [080 依据](../mw080/SOURCE.md)、[末端](../mw080/TERMINALS.md)、[手指遮罩和射线](../mw080/ACCEPTANCE-R1.md)。90050 穿戴和升品分验，90065 列表及升星、90081 名册及实际训练各有业务账本。历史英雄列表直达等适配不追加认定为新批准差异。
- 漂移检查 stale，未刷基线。development SevenDayLoginSystem 的领取挂钩未提供生产发奖，沿用产品村庄候选同笔持久化。核对 XEntityManager.QueryEntity、XPluginUtility.FireEvent 同步派发、PostEvent 排队、UISystem 开关及原粒子启停。未增加事件、预热或配置发现机制。每日按池建条件索引，状态无变化不复制。成长按已提交输入过滤无关通知，圣印最低级单次计算。代码检查通过，证据 Verify/9927fef3-5b5e-4399-b799-7cdf88fefadc。正式架构仍有原 10 个 OXA_CONDITIONAL，五种条件分别 703 文件、22 系统、零问题，见证据根 architecture.json 和 symbols.json。

## 窗口实测

[影片索引](movies.csv)、[点击及 PTS](hits.csv)。片号指本机证据根同前缀目录，capture 下保留 MP4 和时间戳，ledger 为逐步原账本。15 片 5400 帧，34 次有效点击。164305 的 Day5 不存在，164429 的同名按钮有歧义，均未派发。按从零起的 Day4 和真实父级 Progress304、305 消歧后复验。[回放校验](check.py)与[媒体复算](media.py)分别核业务及输入。原片用 analyze-video 做代表区间检查，未逐帧比对原服。

|本机片号与秒数|动作和结果|
|---|---|
|163904、163937 6.258|Joint057-R3end 00007 原哈希 d6a17bc64c9a7fe849925c1d4153208052aa1338fcd70b63f15f3a4b732d9186，仅 daily.day 20805→20817，进入 202，初始 60。|
|164002 2.842～6.491|点击 80011，批收 80002、80008、80011，钻 +60、分 +30。奖励层关闭后 90 箱两层均 live，不拦射线。5～7.8 秒细查，原尺寸 164002-6491.png。|
|164037 2.634～12.720、164149、164203|关页释放，重开两层恢复。7.676 实点第三箱，83008 +15、81001 +2，双层消失。再点与完整重启后只预览，库存和收据一致。|
|164243、164305、164335 4.169、17.511|复制 TrialBusiness/7a8c8a17118a40a79c860385224af4fd/branch，逐字段相等。登录 121 分，进 105，第五日和第一日实点切换。|
|164405、164510 2.720～18.687|未购 301 不发奖，7.300 和 15.046 两次普通领取分别弹奖，31156 从 160→260→380，积分 121、任务收据 62 不变。|
|164538、164617、164630|返回主城，完整编辑器重启。普通五档已领，8.512 未购 305 无发放。期间另有 77006、77016、76081 库存增量，逐次真实差额见 check.py，均未算作阶段奖。|

四档 1080×1920、2160、2340、2400。每日为居中弹窗，无独立 ViewportSafeArea，inset 回报 0。以实测 Bounds 核积分和三箱均在上 96 下 72 内，全屏背景和裁剪行另计。成长页各档实用 1 层模拟，核首末天、末组、积分、提示及关闭命中区。未实测 Android 真机。

## 构建和保存

Android ChunkBasedCompression 实际构建 178.01 秒，[审计](audit.json)与[闭包](bundle-dependencies.csv)复核 109 包、8570 项，零环、零公共反向依赖。每日包 696590 字节，含原跨业务依赖闭包 184183022 字节。成长包 1176926 字节，闭包 68151564 字节。首次延迟调用跨重载未运行，恢复工具编译错误在构建前修正，实际以 JointBundleCheck.cs 同步入口为准。仅资源包，未发布。

用户原档 protected/a、b 双镜像 SHA256 72d45a0c2d5712e333609e931dd5d25e5c5a0d273c0241f76781b16d1b4b4414。全字段 3083874630bac732e36a34f2633aea9b3f03585985bae5d20cf035892cfe61ae。命名空间 9f8d564c7919a92fb687b63447516809e6c3288d5bca1f8227b4a12ee1cb2bd6。仅恢复 Unity 两个会话值，复核 changed 为空。正常环境已恢复，四次 Console 错误 0。

## MW-042 只读查证

可用 Continuous/MW052-R3-113/20261218-100904-685f45d3/checkpoints/00021.json，SHA256 7ca1b0071c681e95d7a79cfb157aabdeecdb8f8a103ca5706cc3f7e4698cdf55。父档 exactTyped 和 exactNamespace 真，backupActive 假。12 月 18 日周五，arena.day 739967、排名 1、参与 7、pending 0，仅 401001 日收据。已自然经过 21 日、28 日周一。下一批在新保护下复制未平移原件，核 AdvanceArena 仅最近一次日周结算、周收据和二次登录不重发。64226 留给 053。本批未签 042。
