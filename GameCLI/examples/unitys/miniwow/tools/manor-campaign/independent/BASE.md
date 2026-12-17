# MW-049 战役独立审查准备记录

2026-12-17，HEAD 0d62b467。只读核对本机历史副本、原表与方法。未启动 Unity，未接收冻结候选，未开始战役正式轮次。以下仅供接续比对。

## 历史范围

- [采集联合 4/4](../../manor-resource-system/ROUNDS.md)及[R4 业务](../../manor-resource-system/independent/R4.md)覆盖此前首采、手领、重启、祝福及恢复。复算 R4.json 为 5b6f2ea5963a8753d0c37cad32058e0909bcc1f9bb631cc2913ba4c6d3ebcca0。接续线来自 R3 末档，R4 从 R3 的第 9 点分叉，不能合并两条线的余额。
- [秘境 3/3](../../manor-mystic-realm/ROUNDS.md)及[R3 业务](../../manor-mystic-realm/independent/R3.md)签收范围沿用。复算 R3.json 为 67233f956e3b6e846842c387ff0f8d1dfe79ea23ba6a9ab4510298489ae13450。Entry 切场约 31 毫秒露底和 Sweep 约 46 毫秒立绘加载仍列为历史边界。其他五支不与 Entry 累加。旧单不重开。

## 可重算的辅助链

相对 client/Library/GameCLI。逐段读 Continuous 下 source.json 的 path、sha256，顺序核 transactions.jsonl 的 parent、sha256 与检查点文件字节。ManorResource/assisted/preferences.json → Manor-R1/04 → R2/17 → R3/25 共 46 个检查点吻合。MysticRealm/assisted/delta.json 引用的原档为 6b72ecb7200a5f16554fa8d8b9c4864745f848f9fcdc4bb2fb9bb4d8fdccd285。辅助副本 468f0386fd8549fa922ea67c60cfa89c16d7b1149712ad8d5510956a52b9d0d3，历史增补含 132、材料及钱包。其后 Mystic-Preflight 至 Preflight5 分别 15、12、33、4、35 个点，再接 R3Entry 12 个点，共 111 个点吻合。Preflight5/35 为 6ec40f9241921d87b733ba672b548f00d9fecc4e5bb803c39f3d473b6404a686。辅助输入不能证明自然经济。

以下文件均在 Continuous/Mystic-R3Entry/20261217-034552-cef66e36/checkpoints。用外层三键反序列化 village 和 chapterid 内层 JSON。

|文件|62810 状态|SHA256|
|---|---|---|
|00001.json|进度 0，未完成|129b68cfea84f9f1c47124f520cab3b6e685bd5f4203aa743aa0bef40e6d8bdb|
|00009.json|进度 1，待领|d237c6783b87fa71ff45afa08b62a861e70548e84f0a2274a2a3cb4cb4bb8bff|
|00012.json|手领后完整重启|6bbb278ef8b36e821d902337d5be90402b985a413275e0440c533d563285a32e|

09→10 金币 823477→823487，任务收据 198→199，末项 62810。10、11、12 任务对象一致。末档 62801～62810 均 status=2，无 62811。08～12 秘境对象一致。难度 1 已过 1 层，run 在第 2 层布局 100102，AP 210，未结算，pending 为空，临时 70062×20。正式库存 70062 缺键，70064×1，70008×12962。采集已有三笔 Delivery，83116×8、83051×8、70064×1。领地等级 2，祝福 2，6 工人，18 条领地收据，62809 激活计数 1，六点均无工人且 endTime 为 0，无待展示采集奖励。

末档无 status=1 随机付费事件、竞技场或塔 pending、挂售、待确认招募和秘境战斗。最近普通战报 103006 已有场次收据。唯一无收据集结 101002 的 de4843a70386444a893ce0b712571cc3 为 [route049.py](../../manor-mystic-realm/route049.py) 已列历史教程项。13 个部署槽，全部探索处于 Home。138 的 pendingStamina=2 是预期剩余量，ExploreEntity.Dispatch.cs 只在 Executing 完成且新增事件收据时采用。保留医院 138、126 的 phase=0、waitReason=4 和 idle.pending=598869，实际启动后复核正常时间推进与资格。

## 冻结后核对依据

- 原表 tbchaptertask[28] 第 11 项为 62811，原定义还含 62812～62815。只追加一个实例，章末保持 0。tbtask.TaskID=62811 条件 147，参数和目标均 1，引导 1060001，手领 70001×10。tbmanorbattle 共 500 条，Type 0/1 分别 400/100。第 1 关 Kill=50，MaxWarLevelID=60，原奖 70062×5、70064×1、70008×4。如果无其他交易或增补，单领关卡后正式库存应为 5、2、12966，秘境仍为 20。主线单领后金币应为 823497。
- 原 HotUpdate/Zombie/ManorWarProxy.cs 214～263、426～540。OnManorBattleNotice 更新协助数。挑战、确认成功只执行回调。取消清待确认并关窗。FinishNotice 传入关卡、胜负、分队战报及玩家结果，逐队移除后才开结果页。Quit 清播放数据。GetLevelAwardRequest 成功才标记 REWARDED 并显示奖励。独立核最终胜利提交、主线观察、关卡领奖和主线手领四处证据。原客户端不能证明服务端伤害或人数强制规则。
- 按战斗验收技能核两种速度、换位身份、逐目标效果、重复与迟到、旧档与回放、退出清理及首次持久变更。源码漂移检查返回 stale，未刷新。历史全项目代码检查保留 ViewportSafeArea OX007、FirstRechargeSystem OX007 和 OX013，架构 9 条 OXA_CONDITIONAL。冻结后按明细比对，另核实体事务、系统事件、视图绑定和资源生命周期。
- [受保护入口](../../continuous-01-14/preflight_chain.py) execute 接收 source、expected，先验哈希及保护。旧 route049.preflight 的 ORDER 止于 62810，不能直接充当扩章校验器。R4 和 R3Entry 的 restoration.json 均 exactTyped、exactNamespace 为真。新跑仍需逐次查当次双镜像、逐值恢复、封片、活动备份、录制进程与编辑器状态。旧恢复结果仅用于历史核对。
