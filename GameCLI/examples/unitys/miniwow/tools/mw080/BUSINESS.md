# MW-080 任务业务开发自测

2026-12-30 北京时间 16:06:58～16:08:10，日志首尾相隔约 72 秒。离线自测使用 MW-079 保留的生产业务程序集和当前产品导出，未操作正式 Unity、用户档、系统时间或任务库。以下只覆盖业务和持久化，真实手势、窗口、遮罩、射线、界面反馈和返回另见主工程记录。没有消耗正式验收轮次。

## 依据及实现判定

- 同版本 [UIDailyTaskType2View.RefreshTasks](../../research/code-study/managed/decompiled/HotUpdate/Zombie/UIDailyTaskType2View.cs#L234) 将全部已完成行收入 receiveIds。前往交 [TaskProxy.GotoTaskGuide](../../research/code-study/managed/decompiled/HotUpdate/Zombie/TaskProxy.cs)，JumpType 为零不启动引导。[UITaskActivityView](../../research/code-study/managed/decompiled/HotUpdate/Zombie/UITaskActivityView.cs#L697) 用 JumpType 控制前往，单项领取传 TaskID 和 Backpack。原始配置依据为 tbfeatureunlock、tbdailytask、tbtaskorientedactivity 活动 5 及 tbtask。
- [每日](../../client/Assets/Scripts/Systems/Home/HomeVillageEntity.Daily.cs) 由 DailyTaskSystem.IsOpen 核 61316，池 1 有 7 项，创建第 2 日池 2 有 11 项。跨日只清活跃积分 20005 和旧期账本。[试炼](../../client/Assets/Scripts/Systems/Home/HomeVillageEntity.GrowthTrial.cs) 由 61422 两侧收据、期间及日序控制。沿用 [MW-040 已批规则](../growth-trial/DELIVERY.md)，第 1～5 日逐组开放，第 7 日仍可领，第 8 日只封存。次数自活动开启累计，等级类由真实目标状态读取，单项实领与阶段箱各自持久化。
- 领地由 62701 两侧收据开门。ApplyManor 按显示 revision 校验请求，只有成功交易才提交。AdvanceManor 和 DeliverManor 共用 Manor、Daily、Trial 副本。RecordManorGather 在本人守方资源点结算时记一次，助威胜利只在本人确属获胜方的助手时计。导航、派遣、召回未给进度。CommitHero 区分合成与升星。StatueProgressFor 只统计 inStatue，按 Tier 和 Quality / 2 过滤。现有业务满足本次目标，保留原生产方和唯一账本，未引入第二套任务状态。
- 参考 development HomeSystem.OnActive、OnDetive、Refresh 的生命周期、实体注册及有效性检查。目标包 XEventModule.Subscribe&lt;T&gt; 和 UnsubscribeAll 负责具名回调和清理，XEntityManager.QueryEntity&lt;T&gt; 未注册会抛错，TryGetEntity(string, out XEntity) 返回字典命中。离线工具沿用 MW-079 的登记方式和 Restore，在真实检查点载入后调用业务入口，不模拟 UI 派发。源码漂移检查为 stale，涉及 XEventModule、XEntityManager、XEventDispatcher 等，未刷新基线。

## 复核

在产品根运行以下命令。重跑 Run.ps1 会创建新目录，扫荡和采集按真实随机结果结算。另一次的输出可将目录末段传给 verify.py。第 113 章 NextChapterID 仍为 0。

```powershell
python -B tools/mw080/check_business.py
python -B tools/mw080/ledger/verify.py
pwsh.exe -NoProfile -File tools/mw080/ledger/Run.ps1
```

1. [静态检查](check_business.py) 通过全部 11 每日及 85 试炼，核对原始条件枚举、形状、参数、目标、奖励、原跳转与任务工作簿、导出表及生成枚举。另核日池、活动分组和三处门槛。复用了 tools/growth-trial/CalendarCases.csproj 的 23 个纯日历及阶段谓词用例，全部通过。
2. [分档准备](ledger/stage.py) 复用 [MW-079 的 overlay](../relic-system/closeout/trial/stage.py) 与 save_db.stage，验证四份历史辅助检查点哈希、父运行 exactNamespace 和 exactTyped 为真、backupActive 为假。在新目录仅平移 growthTrial.period、lastLogin 两个日期值。每档 *-source.json、*-staged.json、*-provenance.json 可复算原始文件、SHA256 及修改前后。未直接编辑任务、激活基线、收据、战果、战力或资源。材料短缺仅通过 CreditGmBalance 交易，见下表。
3. [业务入口](ledger/Checks.cs) 由 [Run.ps1](ledger/Run.ps1) 通过项目 mono64.py 分 12 个进程执行，221 条日志断言含重复的启动前置。沿用 client/Library/MW-DB-20261222/MW079Final20261230_1258/Assembly-CSharp.dll，SHA256 为 c75fdfccd5e3e33daedd1baea02e08d48ea5124b28ec9127fce3e2b877e8f73f，MVID 为 c2a761f1-651a-41e3-878a-b34aed4ce1d4。这个二进制只复用未变的业务方法，不覆盖 MW-080 新的导航代码。
4. [只读复算](ledger/verify.py) 通过 8 份 SQLite 完整性、原始角色差异、数据库和日志一致性、掉落及奖励、收据、重启核对。最终运行目录为 client/Library/GameCLI/MW080Business/32a13c1d3360474c8fa65fa834ca898b。首轮探测 803be4c846c64fe59025704240bd4f97 只跑 land，a50b276552554a7c8a1b4ff310211192 为扩展助威前的预跑，后二者都不作最终证据。

|输入分支与工单目标|实测业务及结果|
|---|---|
|assisted/20261215-070714-02693c75/00011，Manor-R4/20261217-013855-5377188b/00011|day1～4 按日核七项试炼的是否发放，提前及不足均拒领。前两日 61422 已领，领地和圣印仍锁。|
|Manor-R4 同档 land，第 5 日，90081|经验不足失败，GM 70062 补 40。空闲佣兵 1 从 1 级逐级至 5 级，每级消耗 10，旧 revision 重试无效，按最高等级观察，领取一次。|
|land，90032～90035|领地 1→5，83031 消耗 50、120、210、310，70001 共扣 34000。首笔用原有 50。后三次分别先验证木材不足，再以 GM 补 110、200、300，余下各 10 来自前档真实任务奖励。每次新达标一项，旧 revision 重试被拒。|
|land，90065|原有英雄 125、129、133、141、137 各真实升星一次，活动计数依次 1～5。重复旧星级、碎片不足均拒绝。六项试炼合计 83001 增 12、70008 增 600，各项其余奖励逐笔核对。|
|land、land-deliver、land-reopen，80007|领地预览、派遣、撤回、拒绝重复撤回、再派遣均未产生任务进度。退出进程，在途重开时尚余 43291 毫秒，自然到期后两次结算只记一次，点 7 资源 83031 增 8，gathered 从 2 至 3，试炼 90018 同步为 1。80011 不动。错日拒领，日常 20005 增 10、70008 增 20。重新载入七项收据保持，再领均拒。|
|Joint057-R3end/20261218-105636-d352a76a/00003，cheer、cheer-reopen，80011|原在途助威，GuideID 0。跨日由 PrepareDaily 清掉旧 60 分。领主 39 点 50，助威目标 26 获胜，83041 对方从 0 至 11，本方持有不变。只记 80011 一次，80007 不动。新日 10 分、20 钻，重启再领无效。|
|MW052-R3-113/20261218-100904-685f45d3/00021，seal、seal-reopen，90050|第 7 日 StrengthenStatue 成功，战力相关变化由业务自身生成，装配进度仍为 0。原 175 层用自有钥匙实际扫荡两批各 10 次，入包仍为 0。按部位 4、2、1、5、3 依次装入实例 76、79、97、96、95，达标数量 1～5。前四次拒领，第五次领取到账 2 分、100 钻、70043 × 100，跨进程防重。|
|同档 expired|第 8 日拒绝开启及七项请求，封存未改变库存。|

## 交接边界

MW-037、040 保留 blocked 及原轮次。日常 80010 和试炼藏品 9 项已有 [MW-079 收尾记录](../relic-system/closeout/ACCEPTANCE-C1.md)，其余既有证据见 [联合复核](../mainline-final-prerequisites/REVIEW.md)。仍须由各工单结合本批导航决策、实点、动态与活动联验完整性单独核准。离线第 7 日合法收获不证明整条界面链，也没有以此签收 80/120 分阶段、高档权益或到期邮件。

离线日历临时产物位于 D:\sv_client\game-cli\GameCLI\examples\unitys\miniwow\client\Library\GameCLI\MW080\BusinessCalendar，确认本次独占、无链接、无跟踪、无持有进程及文件锁后已清理 13,658,125 字节。业务结果保留供复核，未创建独立 Unity 工程或性能构建。
