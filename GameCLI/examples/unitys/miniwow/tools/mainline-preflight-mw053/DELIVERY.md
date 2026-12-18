# D-PRE + MW-053 联合交付

2026-12-18，Miniwow 本地 Unity 工程。只调整第 1～40 章现有消费机制和受影响 UI，未接通后继章节。打开 [离线总览](index.html) 搜任务、证据和分类。[轮次](ROUNDS.md) · [独立复核](REVIEW.md) · [阻断](BLOCKERS.md) · [准入](HANDOFF.md)。

## 依据和差异

- 原表 tbchaptertask.TaskId 数组定位置，tbtask 定条件、奖励和引导。原客户端 TaskProxy.UpdateTask 接服务器结果，UIChapterTaskView.OnRenderTaskItem 和 UITaskCom 读 TaskDescription。HeroProxy.CallResult、ManorProxy.RequestHelpResource、PvPArenaProxy.StartBattle 与 GuideManager.PopupTips 提供交互依据，不能推定原服务器内部计数。本地在业务结算提交后报绝对值。输入来源和摘要见 [references](raw/references.json)、[mechanisms](mechanisms.json) 和 [历史原件分析](history.md)。
- development 漂移检查见 [原输出](raw/drift.txt)，未刷新旧基线。实查 development 的 GamePlugin 注册与 UIHeroSlot 等单元格用法，对照目标包 SyncFancyView → UpdateData → FancyScrollRect.Refresh / RefreshScroller。安全区改变时沿用 VList 刷新排行。短长切换第 4 名起连续，2340 至第 7，2400 至第 8。沿用 RuntimeSystem 激活订阅与停用注销、TryGetWidget、OpenWidget<T>(Action<T>, Transform) 和立即关闭路径。领地打开时 Tips(20001) 交 UIManor 在当前层显示 1.5 秒，Home 不抢答。
- 医院沿用 WidgetSpritePath.Prepare 提前准备材料图标，异步回调使用本次请求上下文。建造牌按安全区、实际 HUD 和屏幕位置整体移动，价格与 RepairClick 一起。用户最新确认 Q06 等待气泡保留各自挂点，允许互挡、越界及覆盖 HUD 或收益，无单独移位。此决定覆盖历史矩阵 Q06-HUD 的待取证意见。
- 63501 经批准只改本地为“提升环形山脉探索等级”。原文“提升幽暗沼泽探索等级”保存在原始列。地区 4、目标 5、引导、奖励均未改。正式 Excel D686 和 [导出](raw/export2.log) 仅变更 TaskConfig 文案键 1267489677 → 776431108，propLanguage 工作簿只有文档属性变化。[字段对比](raw/text-delta.json) 和验证脚本保留白名单。正式章末仍为 63825。

## 第 114 章契约

|编号|目标 3 的入账条件|不入账|
|---|---|---|
|64221|用户批准按地区 20 随机副本历史胜次，含激活前胜利，不限品质|只集结、进场、败北或异区|
|64222|激活后本人自采或防守成功，资源结算到账|只派工|
|64223|激活后本人进攻且实际获奖|开战、败北、助威|
|64224|激活后本人仍派工助威他人，受助一方最终获胜|只邀请、撤回、失败、本人成为资源获得方|
|64225|激活后常规招募每张成功订单一次，重复英雄转碎片也计，续招按新单|未支付、重复回调或按消耗数量放大|
|64226|激活后实际对战写入结算战报，胜负均计|只开准备、取消、回放、重复退出|
|64227|MW-051 激活后打造成功入库按件|旧库存、只下单或买材料|

三类独立计数按任务键分别持久化于 manor.activeCounts、taskCalls 和 arena.activeCounts。TaskEntity.AcceptsUnfilteredCount 只认 Active、对应条件、空形状、零参数和空列表。事件要求匹配任务键，拒绝广播、带参串账。沿用旧档有效进度，不以历史累计替代。无新增存档字段。TaskReceipt 保持领取防重。用户批准末章全领后停止，无 loop、无刷新奖励，任务提示清空，保留章节与已领状态。

## 证据层级

- [生产程序集隔离核验](raw/R2-production.log) 使用 CounterChecks.cs。助威 39 胜、67 负两档，常规招募 x1、x3 各续两单，验证扣票与后续 80/240 消耗、重复转片、资格和防重。三任务从激活前、1、2、3 到第四次仍 3，旧进度续算。停止、已领重载、未领取保持和后继接口只用内存实例，未写玩家档。
- [R1](raw/R1-runs.jsonl) 常规招募 81001 从 99 至 98，31129 增 10，订单 28→29，a5d02e1955944613a26087d873d190f4 重启保留。未激活独立账本不回填。
- [R2](raw/R2-runs.jsonl) 61502 是已开放的累计条件。十步指引实战胜，票 10→9、积分 1000→1030、排名 443、70042 +30、190003 +6、历史排名钻石 +58。退出、重启、购票取消后无二次入账。领地先取消再派工，资源点 51、受助 39、进攻 26，实际胜方 39，83051 数量 10，损失 0，收益归胜方。队列与结果分别重启。均未发末章任务。
- 运行索引 [validation.json](validation.json) 列测试输入、原始录像、PTS 摘要、镜像、回读和轮次。每个目录的 actions.jsonl 或编号 pointer、transactions、检查点、snapshot 与 recordings-000001/video-index.json 按场景提供原件。路径相对产品根，绝对路径为本机受保护原件。工具预检 61201 只证明取证可用。取消与异常复用 Continuous/cancel/20261215-051058-c1da673b 与 fault/20261215-051418-fbae0ed5，并核本批失败退出。

[R3](raw/R3-runs.jsonl) 按隔离副本仅增加图纸 110321×1。第 1144 帧实际报价购买 76079×12，每件 100，钻石 1340→140，纸仍 1，未打造。整段另有自然产出 76001 +2、77001 +1。退出、重启交易余额和收据不变。灵魂圣所 2400 档点牌后用 Close 返回，未提交建造。两项独立复验通过。R2 的取消前后 00002→00003 仅探索 77001 +1，没有钻石和材料交易。

[工单进展](progress.json) 由 progress.mjs 按版本和旧证据核对后事务追加。053 从 planned 变为 blocked，042、054、078、055、056 保持 blocked，050、059、076 保持 done。未创建新工单，也未改工单定义及依赖。详见 raw/MW-*-after.json、[数据库检查](raw/check-final.json) 与 [就绪列表](raw/ready-final.json)。在产品根执行 python -B -X utf8 tools/mainline-preflight-mw053/report/generate.py 从原件重建索引和 HTML，node tools/mainline-preflight-mw053/check-html.mjs 检查离线筛选。
