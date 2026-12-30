# 成长试炼活动 5 收尾开发自测

2026-12-30 北京时间 15:18～15:26。用户已授权调整隔离存档的时间字段。只使用明确来源的本机测试副本，未操作 Unity、个人档、任务数据库、操作系统时间或产品时钟。开发自测未启动正式验收。

原始运行根目录为 client/Library/GameCLI/RelicSystem/trial-d76a9beea7b84eb194ac7a72a18f48bf。各子目录均有独立 SQLite 库。[只读复算](verify.py) 与 [汇总](verified.json) 按原始运行的精确路径核对。本文相对路径基于 miniwow。

## 时间和来源

- ready 取 Continuous/MW052-R3-113/20261218-100904-685f45d3/checkpoints/00021.json，来源和已知历史辅助见 [前置档记录](../gates/README.md) 与 [集成记录](../../INTEGRATION.md)。原 SHA256 为 7ca1b0071c681e95d7a79cfb157aabdeecdb8f8a103ca5706cc3f7e4698cdf55。父运行 exactNamespace、exactTyped 为真，backupActive 为假。
- [stage.py](stage.py) 调用项目 save_db.stage 到新目录，只在 growthTrial 内平移 period 和 lastLogin。第 113 章初始两值为 739964、739967，活动第 5 日副本为 739975、739978。历史 4 次登录和已领 90001 未改。当前实际本地日序 739979。访问当天由生产 Visit 更新。原始村庄和改动后村庄分别保存在 before-migration.json 与 after-migration.json。
- 已入库分支用 save_db.duplicate 后调整副本 section 表中 growthTrial 的同两项。每分支的 *-source.json、*-copy.json 是启动前两个数据库逐字段导出。*-provenance.json 记录精确新旧值、源和副本摘要。验证脚本反向比对完整数据，所有差异只在被授权的两个日期字段，领取、计数、达标集合、藏品、任务基线、战力、战果和收据均未预置。
- day2 取 Continuous/assisted/20261215-070714-02693c75/checkpoints/00011.json，当前 14 章已领 61422，原登录 1 次。day3 取 Continuous/Plunder-R5Main/20261217-085710-a7bf465a/checkpoints/00171.json，当前 32 章已领 63213，原登录 3 次。分别调整两项后验证活动目标分组开放，不把两份历史档称作连续自然跨日。
- 初版 stage 对整个村庄重复 lastLogin 名称的防护导致 trial-c43e177e4f16458b9db7921b2362a475 在改动前停止，无业务调用。现按字段所属的 growthTrial JSON 段定位，再核对每个变更和完整存档。该目录只保留工具中止依据。

## 执行与原始证据

[Run.ps1](Run.ps1) 复用已有 MINIWOW_OFFLINE 编译产物，MVID c2a761f1-651a-41e3-878a-b34aed4ce1d4。测试时 Home、Task、GrowthTrial 下未发现编译后改动。仅在测试输出目录编译 [TrialChecks.cs](TrialChecks.cs) 与原有存储检查的配置及装配辅助。沿用 XEntityManager.QueryEntity 注册键及 RestoreVillage 对真实聚合的恢复，TryGetGrowthTrial、ReceiveGrowthTrial、ClaimGrowthTrial、TryDrawRelic 和 TryProgressRelic 均由生产程序集执行。14 个独立进程累计 487 条通过断言，包含每次启动重复的前置确认。未替换系统日期接口。

| 分支 | 实测结果 |
|---|---|
| day2 | 活动第 2 日已有 40 项，未发放 90041～90049，9 项均拒绝提前领取。 |
| day3 | 第 3 日已有 54 项，含全部 9 项。真实免费单抽后 GM 补卷 10 张完成十连。30001 共鸣至 3 级后领取 90041，仅到账一次。 |
| ready | 第 5 日 85 项全可见。初始 9 项进度均为 0。第一池实际 70 抽，另补卷 100 张、190003 共鸣石 190 个。每十连保存 draw 结果并按实际持有的精确品质统计。实际养成 5、5、5、3、3 级，90041～49 依次达 1、3、5、1、3、3、5、1、3。重置 10001 后 90043 退为 4、90045 退为 2，均拒绝领取。补升至 5 级后全达标。保留未领 ready/miniwow.db，SHA256 21947c9db2b9dd770f9e228acee5584abf995650a210e049ce8c15db77f3fdb6。 |
| award、paid-reopen | 从 ready 复制，重启后重新读取已持有状态。九笔各为 83001 × 2、70008 × 100、190004 × 1，计 18 分、900 钻、9 张卷。总积分由 2 至 20，正常领取 301。九次错误周期和重复请求均拒绝，重启后原样。 |
| last、expired、expired-reopen | 第 7 日仍能查看 85 项与九项达标。第 8 日关闭，保留未领的 9 项资格，封存不增加任何库存，重启仍一致。 |
| paid-end、mixed、mixed-end | 已全部领取的九项均不再封存。部分领取时，九项中仅 90049 被封存；实有积分 18，普通箱 301 未领时也封存。未领取行的分数未提前计入。 |
| postdraw、rollback | 第 8 日未查看试炼直接单抽，实际结算同时封存先前的九项未领资格，积分仍为 2。独立回退分支只移动日期使 lastLogin 在本地日之后，拒绝打开、领任务和阶段奖，未改活动账本。 |
| milestones | 从已领取分支另开副本，只领取另 19 个已由生产逻辑判定完成的活动任务。合计 29 个已领，实有 55 分。普通箱 301、302、303 对应 5、25、50 分，实际到账 31156 各 30、50、80。304、305 的 80、120 门槛不足被拒，未证实高分档实领。高阶付费轨 5 项均无权益，全部拒绝。 |

复核运行 python -B tools/relic-system/closeout/trial/verify.py。脚本逐项核对时间差异、奖励配置、收据、余额、达标、重启、未领取状态和封存。重跑 Run.ps1 将使用新目录和真正随机的抽取，目标藏品 ID 及资源补给可能变化。不要用新随机输出覆盖此处记录。保留原始日志和镜像供独立复核，未创建独立 Unity 工程或性能构建。
