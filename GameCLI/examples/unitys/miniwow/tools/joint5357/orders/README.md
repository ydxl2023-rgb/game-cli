# 末章招募、竞技场、装备及地区随机战

本组程序从 miniwow 目录执行。正式编辑器由主操作者独占。输入为已经保护原档、启动隔离工程且完成登录的会话。每次输入校验 MINIWOW_SAVE_DIR、播放状态、窗口录制进程和 UGUI 射线。只读账本经 MiniwowChapterProbe.CapturePreferences 取得。脚本无备份导入、模拟回包、调时或任务写入入口。录制产物位于 client/Library/GameCLI/Joint5357 的时间与随机后缀目录，含原始窗口录像、manifest、请求、点击和原始账本。失败后先核对已支付结果再继续。

## 机制和范围

本次读取 development 的 UIRewardEntry.Unref、产品包 UIWidget.Unref(VM) 和 UISystem.OpenWidget<T>(Action<T>, Transform)。复用已有页面、绑定和回调，通过外置指针观察真实界面，就绪后才提交，不额外注册 UI、改预制或改变资源所有权。源码索引检查 stale，560 个文件，未刷新基线。原作依据见[本批源码记录](../source.md)。[proof.py](proof.py)从 tbchaptertask 末章的后三个位置读取 ID，再核 tbtask 原始条件编号、参数、引导、目标、奖励和已安装数据。[battle.py](../random/battle.py)同样核末章首项。

- 招募按原 HeroProxy.RequestCallHero 的 multipleCall 和 useDiamond，由 RecruitEntity.Call 检查收据、支付方式、余额、候选及倍率。每张订单生成一份结果。RecordCallTaskProgress 仅对已下发且符合空条件的活跃任务加一。MiniwowStore.Fields 同步 ledger_taskCalls。每笔核支付、英雄、转片和对应收据，退出结果后重核。原框架无服务器内部计数源码，沿用已批准的本地订单口径。
- 竞技场按原 PvPArenaProxy.StartBattle 的对手和阵容发起。HomeVillageEntity.ChallengeArena 经 FightResolver 后交 SettleArena，扣券、战报和 arena.activeCounts 同一候选提交。结果确认只消除 pending，回放不产生新请求。MiniwowStore.Fields 持久化 arena，Reports 分离战报。核原始压缩战报唯一身份、对手、动作、奖励和胜负。跨日、周档沿用 [MW-042](../../joint4282/arena/README.md)。
- 原 ForgeProxy 发送配方及件数，成功后加入装备列表。产品用 BlacksmithEntity.Forge 核产能、材料、实例 ID 及绝对累计上限，写入新货架件后经 VillageTaskObservations.ReportEquipment 观察。TaskCollectionEntity.ActivateForgeTasks 捕获初始累计，MiniwowStore.Ledger 保存 forgeBaseline 与 forgeCarry。仅新入库量计入任务。核材料、逐件实例号、原货架前缀与累计件数。
- 64221 的 7000071 至 7000073 按 ShowMain、SelectExploreArea(20)、OpenUI("ExploreMapPage") 执行。FocusExploreArea 仅将当前区切至已开放地区，不增加玩家自主选区次数。BattleSystem.ReportSearchProgress 按地区汇总全部品质真实 victories，参数 0 使用全品质。RecordRandomAssembly 扣费，SettleRandomFight 校验当前付费尝试且仅胜利增加次数。事件领奖另走 ClaimRandomEvent。脚本限定具体事件 ID 及对应的出战尝试，双重核对地图和实际结算。参照 MW-072 的真实播放速度操作，等待真实结算页出现。

## 开发验证

以 184604-57b71636/ledger-8.json 为只读输入，SHA256 为 F7C0D0E263A24566E325C373105E9D2164857D74D33E8F543F85623B97DC3EA2。三个订单类任务进度均为 0，打造基线 121，已存在历史胜负、招募及装备。地区 20 已解锁，当前仍为 6 区。离线执行 [reject.ps1](reject.ps1) 使用已编译生产程序集，结果在 reject-f0d45c7130c0434e8c02094ebd3c0087/result.log 和 inputs.json。25 个既有招募令牌、错误支付方式、7 个历史竞技场结果各两种修订、十件材料不足及取消后的重提均被拒绝，完整村庄和七个实际任务状态、基线均未变。无成功事件注入。

招募不足、到期及令牌冲突的早退语句与 5ff2d964e 比对未变，见 [MW-070 R11](../../hero-system/completion/acceptance/REVIEWED-CASES-TOTAL06.json) 与 [该案例具体输入](../../hero-system/completion/acceptance/suite.py#L202)。其历史测试使用独立候选，仅复用拒绝逻辑。Forge 的容量、编号、累计溢出及货架不足检查与 01f4490dd 相同，Stock 由 private 改为 internal，计算体未变。见 [MW-051 E–G/N](../../forge-task-verification/ACCEPTANCE.md)。这些记录不证明本轮新派发后的正向计数、重启或领取。正式实测结果以本批实际运行收据为准。

## 操作

使用 pwsh.exe 在产品根运行 build.ps1 与 ../random/build.ps1，仅编译外置探针。激活后可按合法场景分段操作。脚本不自行编辑存档或切换进程。

```powershell
./tools/joint5357/orders/build.ps1
./tools/joint5357/orders/deployment.ps1
./tools/joint5357/random/build.ps1
python -B tools/joint5357/orders/play.py final call-cancel
python -B tools/joint5357/orders/play.py final call --multiplier 3 --count 3 --close
python -B tools/joint5357/orders/play.py final arena-cancel
python -B tools/joint5357/orders/play.py final arena-replay --close
python -B tools/joint5357/orders/play.py final arena-guide --close
python -B tools/joint5357/orders/play.py final arena --offer 0 --hero 135 --level 1 --close
python -B tools/joint5357/orders/play.py final arena --offer 4 --team 0 1 2 3 4 --close
python -B tools/joint5357/orders/play.py final forge-cancel
python -B tools/joint5357/orders/play.py final forge --count 4 --close
python -B tools/joint5357/orders/forge.py forge deploy
python -B tools/joint5357/orders/forge.py forge guide
python -B tools/joint5357/random/battle.py final battle --wrong
python -B tools/joint5357/random/battle.py final cancel
python -B tools/joint5357/random/battle.py final battle
```

每次实际阵容、胜负、库存和出战资格由当前业务状态决定。--pending 只用于单次招募或竞技挑战，在已提交且未确认时停止，按实际恢复页面使用 call-ack 或 arena-ack。proof.py resume 接受重启前后两个原始账本路径，仅复核三个系统的持久字段。完整编辑器退出和新进程启动另由主操作者记录。

## 按英雄选择与推荐引导

190628-f44c4090 使用排序位置 6 选到 166，战报 arena:9 显示 38 个动作、胜利。按 ID 选择的命令使用 HeroCard 对应 BlacksmithHero.Trade 加一的筛选按钮，核 VMArenaHero.heroId 及战报提交后的 attack。135 的 Trade=2，对应 TradeSelectButton3，原输入为 1 级。结果由实际战斗决定。

原 ForgeProxy.RecommendForge 检查上阵英雄、当前装备、可用库存和本店最高普通配方。UIShopRecommendCom.Refresh 在无推荐时清除点击，产品的 UI 按 RecommendVisible 隐藏入口。当前 15 名上阵者均为 6 阶品质 4，超过 15 级武器店最高普通配方 5 阶品质 2。故另用已领全旧档副本，通过真实英雄页面卸下 149、按 Tank 筛选装入 125。卡片同时核对当前 VM、FancyGrid 可见索引及射线点击对象。原有 125 武器为 310201，库存无更优可用武器，预期推荐 510201，消耗 76059×24、76066×10 和 70001×3091。补给由主操作者在该独立副本记录。

[forge.py](forge.py) 沿原 tbguidetask 后继核 1041001～1041010 的类型、参数和弱引导属性。1041004 确认后即取入库账本。1041007 推荐有可售件时按原 UIShopRecommendCom.OnClickDealRequest 打开交易页，脚本实点关闭以返回底层英雄行。1041009 与 1041010 同指第一行交易键，原 UIEquipmentDealView.OnClickDealBtn 在预约成功后 CloseView，产品 RefreshDeal 也关闭已预约的交易页。若该目标已消失，保留实际关闭记录，不能计为又命中一次。proof.py sale 用入库和实际成交后的两份账本核同一实例、营业额和销售数量，另列买家钱包，检查交易不另增打造次数。
