# MW-056 独立验收输入

## 历史链

从产品目录执行 `python tools/mainline-chapters-27-40/independent/restore/ancestry.py`。回溯 [末点与逐段哈希](ancestry.txt) 至 Campaign-R2Main 的 00020。六次 Plunder 运行共 580 份检查点，逐文件核对交易账本的 parent 与 SHA256。两次补给由 delta.json 回溯父档，对比全部偏好和村庄字段，仅 village.items 中 16 和 4 种正增量。未取 R6 或其他助威分支。此处只证明历史辅助输入可追溯。

同目录 `python ledger.py --history` 的 [78 行历史记录](history.csv) 以原 tbchaptertask 顺序列出。定位本机 client/Library/GameCLI/Continuous 下 case/run/checkpoints。逐笔从 transactions.jsonl 找新增任务收据，实读相邻前后档，验证两份 SHA256、父链、目标进度、待领变已领、旧收据无丢失、仅新增目标收据、背包实际增量与 tbtask.Reward 相等。62701～62702 来自 Manor-R1/R2，62703～62810 来自 Mystic-Preflight 系列及 Mystic-Entry，62811 来自 Campaign-R2Main，余 59 项来自 Plunder 主线。全部 78 项通过历史账本复算。各次操作和画面仍以各工单独立报告为准，未重跑旧路线。

MW055-R2/20261216-114129-211c57e8 的 00022→00023，4e5566bd101a45ee88c23a04c77ce9e2 同一笔领取拆为 tax.collectionReceipts 75、idle.receipts 655390，70001 增 655465，税次数 8→9。R5/00283 两份账本均保留此号与原值，总税次数 12。原 TaxProxy.RequestReceiveTax 随应答清零，本地 TaxEntity.ReceiveTax 校验非空收据、金额、余额及防重后才递增，TaxSystem.RefreshTaxPages 回报累计值。63499 若在派发时达标，不能算作第 34 章新领税；仅挂机边界沿用 [历史隔离验证](../../../idle-production/independent/functional/r1.md)。

## 迁移方法

R5Main/20261217-085710-a7bf465a 取 00274、00279、00283。62908 分别为进行中、待领、已领，前四项均已领。旧 63011 为 1，未见 62907 记录。原 UIMainView.RefreshTaskCom 先依章节数组找状态 1，再找状态 0，UIChapterTaskView.OnRenderTaskItem 仅给状态 1 绑定领取。TaskProxy.OnChapterInfoUpdateNotice 更新整章。离线产品的 TaskCollectionEntity.RestoreSnapshot 从既有收据复原，按章节数组补齐缺项，再尝试 AdvanceCompletedChapter 和 DispatchCapabilities。ManorProgressFor 读取每个任务自己的 activeCounts，RecordManorTask 仅变更当前 Active 且匹配成功类型的计数。

[run.ps1](run.ps1) 复用上批独立运行方式、Unity Bee 响应文件及 CampaignLifecycle 内存 PlayerPrefs，使用独立 Mono 进程。参考 development 和 Miniwow 的 GamePlugin.ReadConfigFiles、TryGetExcelFields，按导出名和 IConfigData 绑定生成配置。产品 XEntityManager.QueryEntity 按类型名查询，测试进程仅注册必要实例。每份输入重建两次，核累计只写一次、任务集合和每条旧状态、激活基线、引导、未结对话、追踪、经济收据及其余偏好逐值一致。复用 InstallTasks 内部数据路径，界面、协程及完整重启需另取 Unity 实跑证据。
