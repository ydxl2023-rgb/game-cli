# MW-024 首关 101001 整改记录

2026-11-30，工程为 Miniwow/client，分支 codex/mw024-first-stage，起点 9c353c1。MW-024 的数据库历史状态为 done。本轮针对 HANDOFF 步骤 1–5 追加首关专项证据。

## v2 基线与开发回归

使用 MiniwowFirstBattleProbe.Backup 备份本地村庄、开场和任务键，在登录前调用 Prepare。由主城打开选关，点击 StageClick、SelectClick 和 GatherClick。用 Report 记录运行时名单和完整战报，用 Snapshot 读取通关、任务、收据和余额，用 BattleObjects 统计三路房间及场景。每组测试结束时在 Play Mode 中 Restore。

| 输入（英雄 125 / 129 / 133） | 结果 | 逐路剩余生命 | 原版与新版动作对照 |
| --- | --- | --- | --- |
| Prepare(true)，100 / 100 / 100 | 3 路胜，首关通过 | 65 / 58 / 44 | 51 个有序动作的旧版字段逐项匹配 |
| Prepare(false)，15 / 40 / 100 | 1 路胜，首关失败 | 0 / 0 / 44 | 40 个有序动作的旧版字段逐项匹配 |

胜利和失败使用同一规则版本 2、同一源表 propFight.xlsx。开场时任务 60111 为 Active，金币 19000。最后一路结束并提交后，胜利使任务可领取，余额仍为 19000；失败可以重新集结。实际点击任务栏后余额 19400，重复领取及停止 Play 后重新登录均为 19400，领取收据仍在。回城后开发探针记录到 0 个战斗场景和 0 个房间。

[改造前 Unity 原始记录](baseline3.jsonl) · [改造后 Unity 原始记录](dev-final.jsonl) · [有序动作对照](comparison.json) · [胜利画面](win.png) · [失败画面](loss.png)

## 实施入口和参考依据

1. UIBattleEntry 保留当前卡片的配置 ID，选择请求携带该 ID。BattleEntryEntity 校验选择和集结名单，并冻结开场数据。沿用村庄每个英雄配置只拥有一个实例的存档约定。本场英雄实例键依拥有键排序分配，怪物使用本场唯一负数，模型键单独保存。
2. FightResolver 沿用 v2 的本地普攻、反击、整除取整和胜利路数条件。FightReport 增加独立的格式版本 2，并记录路线、交战、回合、施法者、效果组和有序目标。旧版 actions 字段可反序列化。旧扁平报告缺开场阵容，本轮的冻结配置重播放样使用新格式报告。
3. development 的 FightRuntime.SetFight、InitStateMachine、OnLoadEnter 通过当前对局和状态回调管理显示。Miniwow 沿用 GameRuntime 的 Load / Ready / Unload / Stopped 及现有 map_0 三房间。UIFight 的英雄资源由 MiniwowBattleSceneSetup.BindHud 按配置键绑定。BattleLaneView 用战报实例映射骨骼与血条，播放等待 Spine TrackEntry.Complete 和移动结束。缺少攻击片段时由移动结束推进。
4. FightRuntime 在所有路线完成后发送 FightFinished。BattleEntrySystem 校验有效 Runtime 已结束且持有该报告，HomeVillageEntity.SettleFight 在一次村庄提交中保存场次收据、最近战报与通关集合。任务继续使用既有 TaskProgressReported 和任务手领事务。中断采用放弃本次未提交播放的行为。技能公式与同时触发顺序沿用 v2 已有范围。
5. 沿用目标 UISystem.CloseWidget 的 Type[] 重载清理加载请求和已开页面，系统停用先退订。FightClosed 携带 Runtime 所有者，加载回调校验活动实例，房间卸载持有本场 Scene。开发代码和架构检查均通过。[代码原始报告](code-final.json) · [架构原始报告](architecture-final.json)

development 索引检查仍报告 stale。196 个路径中，140 个的差异可由 CRLF 转 LF 完全解释，另 56 个的行数及声明索引相同，字节哈希有差异。此次按当前源码核对了上述参考方法及目标重载，未重置共享索引。[漂移明细](reference-drift.json)

后续工单 MW-025 是从新号复验第一章经营及战斗闭环，另行排期。
