# A5 任务进度事件研究

## 现场与参考

本轮核对见 drift.json，560 文件中 205 项漂移，未更新参考基线。三层 AGENTS、Miniwow 项目规则、runtime-conventions 高频事件和生命周期、开发工作流、Oathx development-rules、Core 和 Entity 要求沿用权威实体和实际事件时序。目标版本以本批次 projectstart.json 为准。

* development 的 HomeSystem.Refresh 通过 QueryEntity<T> 读取注册实体，FunctionManagerEntity.Refresh 用实体私有状态计算变化。这里保留实体职责，但不照搬示例的遍历所有配置。任务系统有真实条件、发放次序和奖励收据，需要按有效状态索引。配置仍由 GamePlugin 装载，运行阶段只读 TaskEntity.configuration。
* 目标 XEntityManager.QueryEntity<T> 使用 EntityKey<T>.name 查字典，缺失抛错，在 TaskSystem 已激活的回调中继续使用。RuntimeSystem.Active 处理重复激活，TaskSystem.OnActive 注册具名回调，OnDetive 先 UnsubscribeAll 再清理引导和窗口。TaskCollectionEntity 为插件启动实体，索引跟随实体恢复和 Destroy，不能在一个页面关闭时清除。
* XPluginUtility.FireEvent<T> 同步经过 XPluginManager、XEventDispatcher.DispatchEvent、XEventModule.Trigger。Trigger 直接枚举 listener.events，不能在嵌套回调中改监听。PostEvent<T> 将不在队列的消息入队，下一次 DispatchEvents 消费。目标 Subscribe<T> 使用 GenericCallback<T>。优化不增删框架订阅、不改变同步交接。
* 原 OnProgress 每次 GetTasks 生成 List 与只读包装，枚举所有任务。TaskEntity.Apply 首先检查负值，随后判断活跃、定向 ID、类型、Matches、GetObservedProgress。物品列表去重、负值与溢出、锻造基线和可下降进度仍由原方法判断。空集合时没有 Apply，非空集合收到负值时即使条件不匹配也抛 ArgumentOutOfRangeException，应保留该差别。
* VillageTaskObservations 两条路径会在遍历中同步发事件，当前持有的是任务引用的独立有序集合。快照冻结范围而非状态，重入前存在的引用仍读最新状态，重入时新增的任务不进入外层。Home 的 ManorTasks、Tower、Arena 和 Recruit 的 RecordCalls 只需要特定条件的活跃任务。Recruit.Execute 只需 IsActive；Battle 的首战标记只按 ID 查询，涉及独立系统时严格控制范围。GrowthTrial 和 Daily 各自 new TaskEntity，不能加入主线索引。
* TaskCollectionEntity.OpenChapter 在所有候选通过验证后追加，章节转移可能沿用已发的能力任务。RestoreSnapshot 将当前章节任务优先加入，然后才是其他存档行，CaptureReceipts 又按持久 ordinal 复用旧记录。两种顺序用途不同，索引必须按实际 tasks 顺序，不能按 ID 或保存顺序重排。
* 成功改变进度后按原顺序调用 QueueDialogue，Save 成功后才安排对话、公告和 TaskChanged。Save 失败时销毁实例并从 committedTasks 重建。Claim 只操作 Completed，Grant 期间先置 Claiming 且回滚，成功后由原 OnClaim 完成换章、派发和通知。此链不新增事务。

## 对照工具

仅处理批次的独立 Player 观察器。A5/taskprobe.py 中 patch(source,indexed) 插入 taskprobe 命令，可与 NPC/micro.py 组合。旧路径 indexed=False，A5 起用 True。可选 trace(lines,project,target) 在诊断副本的编译响应中替换 TaskSystem 输入，记录自然事件，不添加业务订阅。退出时 notes.tsv 的 taskEvents 包含通知数、其中定向数、Apply 次数、返回 true 的次数。累计值会受正常时间和后台进度影响。工具不主动派发通知、不调用 Apply、不读取存档文件、不操作奖励。

taskprobeN.tsv 按全部条件广播、逐个已发 ID、条件错配和未发 ID 查询，比对对象身份、数量和原次序。taskbenchN.tsv 仅在 AUDIT_ALLOC 版输出，每种 10 次预热后 10000 次查询，测量选择和最前置筛选的时间、扫描数与字节，不是完整业务帧。两端以同检查点、同操作目录执行 python -B A5/compare.py 原目录 新目录 新文件.json。无多候选的窗口不能单独证明多任务等价。计时与分配窗口需要独立于帧率测试。

自测 check.log 使用现场过期 1300b0aP 项目响应，缺少部分已加入的模块，不能用于现场编译。editor-check.log 用现有 1300b0aE 响应和离线 Roslyn 编译基础只读探针通过，有两个旧警告。两次都不启动 Unity。新建非开发 Player 实测由主操作员统一执行。

## 验收边界

查询一致与奖励发放分别判断。需覆盖无任务、错配、同条件多任务、重复、负值、同帧失效、嵌套派发、跨章重载、重复领奖、失败恢复、退出后无残余。需要游戏流程验证的项目只采用合法隔离检查点和正常业务入口，不通过改档、时间或资源满足条件。
