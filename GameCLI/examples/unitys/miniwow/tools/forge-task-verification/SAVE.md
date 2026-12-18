# 基线与恢复

TaskSystem.SaveIssuedTasks 先 ActivateForgeTasks，随后 collection.Save 再报告。OnRewardsRegistered 恢复时先 ReconcileRewards，再补缺失基线，最后重放绝对值。只有 Active、条件匹配且基线为空才写一次。零是有效基线。旧档保存已有进度为 forgeCarry，基线取当前已提交生产总数。TaskCollectionEntity.RestoreSnapshot 从 TaskReceipt 恢复，TaskEntity.Restore 拒绝负值、不合法 carry、瞬态 Claiming 等。

TaskEntity.GetObservedProgress 计算 carry 加超出基线的件数，新增量最多为目标减 carry。Apply 忽略等值、迟到低值和非活跃实例。任务跟随实际派发时点，前往、切页和再次显示不重置。每个新实例独立捕获。完成后手领，Claiming 阻止重入，Claimed 拒绝再领。HomeVillageEntity.Grant 已有任务 ID 收据时幂等返回，正常奖励和收据一起提交，ReconcileRewards 只补对已付款且仍 Completed 的确认。章内任务按配置派发，全领才检查下一章。

ExecuteBlacksmith 在 ActivityCandidate 上执行。Commit 保存村庄后更新内存，清选择，随后通知任务。经济与任务不是跨键原子写入。已存基线时，若经济已存而观察中断，重放 committed forged 可恢复。无基线旧档无法逆推历史，沿用已有进度。拒绝交易不会生成实例。本次增加提交前 ID、负计数和总数空间检查，不修写既有损坏档。未模拟断电、磁盘损坏。

证据分层见 ACCEPTANCE.md。真实重启指退出 Play、重新进入运行域和重新登录。隔离测试的任务收据序列化、测试接收器与自然发奖分开记录。未修改玩家任务、制造记录、收据、时间或派发边界。
