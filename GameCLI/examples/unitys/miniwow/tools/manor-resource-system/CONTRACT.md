# 领地资源及祝福运行契约

2026-12-16，工作区基线 92f520fa。主工程仅 examples/unitys/miniwow/client。配置与数值参见 [TABLES](TABLES.md)，章界与任务见 [CHAPTER](CHAPTER.md)，素材见 [VISUAL](VISUAL.md)。功能与画面签收只以 [轮次记录](ROUNDS.md) 为准。

## 已确认的本地规则

本次会话集中确认了以下原服缺失的产品决定。客户端协议中的响应字段不能证明服务器用了这些公式。

- 62701 持久领取后，首次实际进入创建一级领地。按 InitManorResource 原顺序与 Postion 取六点。按 InitWorkerNum 创建 6 个独立的 DefaultWorkerTemplate 一级实例，天赋 3～6 均匀取整。初始人口按已有工人 PersonNum 合计 12，购买只增承载。其余工人来源涉及未开放的玩法，默认模板独自不构成任一羁绊。
- 按 UIManorWorkerInfoView.GetWorkerCombatPower 计算战力。向己方零点每秒推进总战力 × 60 ÷ SpeedWeight × 疲劳百分比，限 SpeedMin 至 SpeedMax。原端用 speed/10000，产品保存换算后的每秒距离。按毫秒向上取整截止。派遣、换人时定速，召回保留当前位置，队伍清空不产出。每点结算增加 1 疲劳，按 DailySetting 的日界重置。在线和离线使用相同绝对截止时间。
- 按 ResourceLimitLevel 权重取类型，按原 Manor_LvDesc_2 从 max(1, MaxLv−2) 至 MaxLv 均匀抽级。随机资源只抽一项，数量在对应闭区间内均匀取整。每 2400 秒补一个空位，离线 604800 秒停止补点，在途任务仍结算。首次免费，后续每 86400 秒一次。普通券当日第 n 次消耗 ceil(1.2^(n-1))，刷新时保留在采点。木材卡按当前 SuperCard 及 SuperCardResource 加权产生一个木材点。枫叶无保底。
- R1 后复核原界面第 4 条为木材产出状态。Stone 对应 83031～83033 木材，Mine 才是石料。用户确认以本项补充为准。6 级起累计本级实际到账木材，达到 0、20、70、100 分别给 Stone 类型权重乘 120%、100%、70%、50%，与其他权重一起抽取。升级归零。原 ManorProxy 的 stoneOut 只证明下发字段与升级清零。木材卡仍单独抽取，下一等级换卡时必须先用完旧卡。
- 每个成功到账点单独计数，首次永久，后续只累计已激活的匹配任务。Aura 从 0 开始按成功升级累计，按表对适用英雄逐级累加。领地第 8 级后的战役限制保留。

## 生命周期及事务

- development 的 GamePlugin.InstallSystems 以配置装配，Miniwow 的 MasterSystem.OnLoginSucceed 按数字 ID 10022 请求激活，Unload 遍历系统表卸载。实核目标 RuntimeSystem.Active、XCoroutine.Run/StopCoroutine、UISystem.OpenWidget、TryGetWidget、CloseWidget 与已有 GraveyardSystem、StatueSystem。源码检查返回 stale，参考工程有框架、示例、生成物差异，未刷新共享基线。实际使用目标包的取消与卸载行为。
- 原 ManorProxy 接收 ManorInitResponse、进入场景，资源和工人由 Notice 更新。产品为本机单人存档，ManorSystem 在 HomeReady 安装时钟，World 进入，离开页面不终止结算，HomeSessionClosing 及 OnDetive 停时钟并取消页面。没有连接原服，没有对手或外部权益。以 HomeFacilityPresentationChanged 管理主城显示及输入。
- 原 RequestSetWorkersTest 只取预估，RequestCarryResource 防守分支提交 ManorCollectRequest。产品 ApplyManor 复核页面 revision、当前点位和占用，预估在脱离原档的副本上计算。单工人和整队召回对应 RequestRecallWorker、RequestRecallQueue。活动队列唯一所有者为资源实例的工人 ID 列表，资源替换生成新实例。相同队伍保持原截止。刷新及到期处理先于新指令，过期指令不消费。未接抢夺、助威、战役、秘境。
- 所有业务修改通过 HomeVillageEntity.ActivityCandidate 复制，保留冻结战报，Commit 一次写入 home.homeentity.village。旧档没有 manor 时由属性初始值建立未创建状态。到期按截止时间、实例号排序，结算同时加库存、释放工人、移除实例、记 Delivery、更新 gathered 和 activeCounts，待展示奖励确认只清展示。派工、刷新、升级和召回保留递增 revision 收据。时钟回拨不倒退进度。没有把动画回调设为结算入口。
- VillageTaskObservations.ReportProgress 在提交后重投绝对量。任务自身键和村庄键仍按原有收据协议恢复，没有跨键物理原子性保证。未测试操作系统强杀、磁盘损坏或恶意调时。英雄新快照消费 Aura，战报沿用原冻结值。

## 测试链

历史 R9 00211 → R10 00001 至 00034 全链已核，实际目录为 client/Library/GameCLI/Continuous/MW055-R10/20261216-135621-c287b33f。预检不再补给。整批派生只向该辅助档的副本增加 83038×4、83028×1 和 83031×50，派生 SHA-256 为 b38bc7d7a6835ff628e20dcd2e25fada90d6d03a46837229e30b97a2a65e37a9。父哈希、差异与原始副本在本机 client/Library/GameCLI/ManorResource/assisted。辅助耗材只验证消费。采集来源必须逐笔核实际到账，未声称从新档自然贯通。

- 用 recovery/recovery.ps1 读取当前 Assembly-CSharp.dll 的 RestoreSnapshot 和 AdvanceCompletedChapter。五份 R10 原档 00002、00017、00030 保持 26，00031、00034 转 27，均保留 185 条任务记录，未调用领奖。见本机 ManorResource/chapter-recovery/result.txt。
- isolated/Transactions.csproj 链接正式方法与安装数据，用内存存储验证第一版 65 项，R2 为 76 项，R3 复用输出路径并另存 isolated3.log 更新到 77 项，含中断、重载、部分召回、过期拒绝、疲劳跨日、十天离线、采集条件、领地升至 8 后拒绝、Aura 30 与 31。见本机 ManorResource/isolated.log。以上均为隔离证据。
