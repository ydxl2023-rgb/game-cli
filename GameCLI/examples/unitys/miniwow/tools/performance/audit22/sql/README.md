# 存档、主城与战斗专项

2026-12-22 · Windows x64 · 当前工作区 · 单独的离线试验

**建议第一阶段处理主城逐帧的医院和旅店视图，以及生命值读取时反复构造完整装备属性的问题。** 第 41 与 113 章，仅将主城每次 Tick 固定走到的六次访问投影按实测单价相加，就有 20,256 B。两章的 Core 候选均为 7,960 B。两者有不同的触发时机。禁止把一次候选的成本当成每帧的 GC，或把这里的分配总量当成堆上留存的对象。

## 证据及边界

- 以 af6b07b93 为 HEAD，读取当前磁盘上的 Assets/Scripts 及本地 SQL 包，保留原有未提交差异。运行前后核对参与编译的文件哈希。详见 [源文件、程序集及依赖清单](run-20261222-181145/build.json)。两个旧 CS0108 警告见 [编译日志](run-20261222-181145/compile.log)。编译使用当前 Unity 2022.3.61f1 的 Bee 引用和 Roslyn，进程为独立 Python 载入随附的 x64 Mono SGen，无 Editor 或游戏生命周期。计时不适用于 Android、IL2CPP、整帧、GPU 或磁盘设备的理论上限。
- 沿用 development 的 HomeSystem.Refresh 中先查询 Entity、再向页面投影的机制。目标 XEntityManager.QueryEntity<T> 在未注册时抛错。原应用权威状态位于 HomeVillageEntity.state。离线样本从实际 MiniwowStore.LoadVillage 读取活动数据，直接绑定无 UI 的数据所有者，跳过 Unity 启动、配置依赖迁移与时间补算。临时编译增加 partial 测量入口，只在 Validate(staged) 后保存一次已导入连接的计数器引用。SQL 仍由本地 SqlDatabase.Open、Transaction<T>、Migrate 实现。参考源码索引检查为 stale，未修改共享基线。所有源行号以下默认相对 client/Assets/Scripts/Systems。
- 以 tools/save-db 的章节和状态清单定位 [第 1](run-20261222-181145/chapter-1.json)、[15](run-20261222-181145/dispatch.json)、[20](run-20261222-181145/healing.json)、[27](run-20261222-181145/chapter-27.json)、[41](run-20261222-181145/accepted-event.json)、[113](run-20261222-181145/chapter-113.json) 章历史记录。核对同一日志相邻 parent、目标 SHA-256、章节及开场类型。15 为派遣中，20 为治疗中，41 为已受理事件。这些输入保留原历史辅助条件，来自不同分支，不代表单档自然通关或严格变量控制。
- 每组使用单独的全新目录、MINIWOW_OFFLINE、UNITY_EDITOR 及 MINIWOW_SAVE_DIR。首次导入后关闭，使用 SQLite 在线备份生成独立镜像和第二份封存副本，校验一致、profile.initialized=2、完整性、外键与战报摘要。另起进程重开。六组原始历史输入和该轮测试库在只读测试前后文件哈希均无变化。专用写入对照用独立 io-control.db，不修改游戏进度。未访问个人正式存档或个人输入副本。全局个人档核对见总报告。
- [完整统计](run-20261222-181145/verified/complete.csv) 与 [逐条原始计时](run-20261222-181145/verified/all.csv) 含 286 组、16,272 条。首轮 stdout 带两个 UTF-8 BOM，原始 samples.csv 与 summary.csv 漏掉 12 个首行。两者保留追溯，正式统计按 verify.py 从全部原始日志重算，逐组校验样本数。启动类 n=1，重开预热 4 次取 30 次，其余预热 6 次取 60 次。Stopwatch 最近秩 P50/P95/P99，P99 对 n≤60 等于最大值。GC.GetAllocatedBytesForCurrentThread 计当前线程创建字节，GC.CollectionCount(0) 为区间差。输出、哈希、校验不在计时内。单组顺序运行存在 JIT、内存回收及外部负载偏差。
- 首轮窗口 18:11:45–18:13:26 与 Unity 副本并行，尤其写入尾部不宜用作稳定预算。库、镜像、业务输入、程序集保留在 D 盘独立工作目录，路径见每组元数据。公开目录仅包含测量结果和校验信息。未运行历史脚本中的改档、故障注入或 UI 操作。

## 数据规模和加载

英雄列是 recruit.heroes 的集合长度，主角可能另计。派遣、医院和旅店是存储的全部记录，包含已结束或在家状态。建筑列为 ledger_buildings 行数，无法直接等同场景中的模型数。

|章|英雄 / 派遣|医院 / 旅店|建筑|任务|战报行|库文件 B|首次导入及读取 ms|其中 COMMIT ms|新进程重开并读取 ms|进程内热重开 P50 ms|热重开分配 B|
|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
|1|2 / 3|1 / 3|2|18|1|225280|1875.38|1345.16|207.66|1.591|414808|
|15|13 / 14|9 / 6|5|102|9|1581056|2084.74|1228.62|227.98|4.418|1360296|
|20|12 / 12|10 / 7|5|134|13|1593344|1666.67|670.06|230.17|4.008|1117656|
|27|15 / 13|9 / 12|6|193|18|2195456|1494.13|407.22|250.24|5.768|1506328|
|41|29 / 30|16 / 29|6|336|22|2932736|1585.90|371.51|252.84|8.557|2590928|
|113|29 / 30|16 / 29|6|748|20|2592768|2476.63|1019.10|253.43|9.041|2796720|

首次导入包含建库、升级、三键导入、强一致回读检查、发布、重新开库、LoadVillage 和 LoadTasks，包含首次方法编译与 JSON 合同初始化。新进程重开不含启动 Python、初始化 Mono 的耗时。热重开计时结束后才 Close，未清操作系统缓存。与历史 8.86 ms 对应条件最接近的是第 113 章热重开 9.041 ms，P95 为 11.822 ms。初始化后同连接单独读村庄为 6.069 ms、15 次查询、2,516,728 B，读任务为 0.472 ms、2 次查询、263,112 B。两者分别测得，不能用 P50 相减来精确分解初始化。

第 113 章导入加首次读取 87 次查询、2,138 次写语句，分配 420,003,784 B。第 41 章对应 91、1,313、474,009,984 B。两组重开含检查共 25 次查询、0 写。大量临时分配与峰值常驻内存应独立核对。Home/Storage/MiniwowStore.cs:156–204、272–306 按顺序执行原文 JObject.Parse、ToObject、期望值序列化、战报冻结、写入、读取、恢复战报、二次序列化并两边构建 JToken 做结构比对。已有库不再重复旧键导入。快速检查会访问数据库页，所以不能保证已有库每次打开都独立于历史大小。

[SQLite 连接指标](run-20261222-181145/cache.csv) 取同一独占连接的 sqlite3_db_status 原生值。第 1 章打开后的页缓存 253,464 B，第 15 章 1,693,976 B，27、41、113 章约 2,111,776 B。第 113 章读取战报前后页缓存未变，schema 从 11,568 到 11,576 B，已结束语句占用 0 B。SQL 包 Query/Scalar 在 finally 中释放语句，Close 释放连接和 owner 文件锁。这些值是连接内部分类，不能再加到进程 Private Bytes 得到总内存。未据此推算堆上对象深度、进程其他原生堆或系统文件缓存。

## 候选写入、存储域与历史

|章|Core B|Rewards B|Dispatch + Events B|CaptureActivity B|CaptureEquipment B|CaptureDispatches B|六次医院旅店投影合计 B|
|---:|---:|---:|---:|---:|---:|---:|---:|
|1|1776|2184|4152|61256|1224|40136|4024|
|15|4032|7736|15656|215344|8848|139688|8920|
|20|4616|8288|18736|172184|11224|79128|9520|
|27|5048|8720|26120|238952|16496|105440|11496|
|41|7960|15584|35024|426896|31784|170664|20256|
|113|7960|23184|34896|433272|31784|170664|20256|

第 41 与 113 章的 Core 成本相同，奖励集合继续增长，任务记录从 336 增到 748。第 15 章的派遣投影、探索域和加载分配反而高于 20 章。进度、英雄数、历史战报数和成本之间缺乏单一线性关系。历史 2,344 B 来源为另一份私有输入上的候选准备，无法作为所有事务的固定数值。当前六档的 Count 连续 10,000 次均为 0 B，P50 为 58.6–75.1 µs/万次。HomeVillageEntity.cs:722 直接 TryGetValue，适合作为其他标量读路径的对照。

Home/HomeVillageEntity.Candidate.cs:110–117 的根 Fork 后始终复制 items、growth、healthPoints、heroGoldById。第 113 章独立测量各为 3144、2144、1184、960 B，合计 7432 B。默认复制有 Commit 内英雄初始化、升级、生命上限和金币补齐的依赖。禁止删掉这些副本或对未提交状态就地修改。派遣还会复制 heroExperienceReceipts、每名英雄的 Fork、事件收据和计数，Events 加入 randomEvents，见同文件 239–278。派遣用 Fork 共享已冻结的狩猎数据，传给外部的 CaptureDispatches 则复制嵌套对象。HomeVillageEntity.Snapshot 会额外恢复历史，业务页面禁止调用。

[25 个 section 的实际 UTF-8 长度](run-20261222-181145/sections.csv) 显示，第 113 章 264,112 B 中 explore 141,756 B，占 53.7%。其派遣和搜索子树重编码后约 87,722 和 34,586 B，此处为 Python 紧凑重编码长度。税收 30,712 B，招募 16,477 B，庄园 15,944 B，装备 13,577 B，成长 1,140 B。Home/Storage/MiniwowStore.Fields.cs:196–259 检查 VillageCopy.Same，变更才进 Ledger.cs:103–107 序列化整域。第 113 章单次 JsonExplore 2.237 ms、1,326,472 B。JsonEquipment 0.156 ms、102,184 B。JsonGrowth 0.015 ms、11,512 B。JsonExperienceReceipts 0.041 ms、35,568 B。这是序列化单项，未含 UTF-8 绑定、数据库或业务规则。优先评估按英雄拆派遣、按身份拆搜索和事件收据，并让版本迁移、血量、耐力、随机事件、税收及任务观察保持同一事务。成长暂缺拆表收益。装备和税收需按实际写入频率再决定。

第 113 章同值候选直调 SaveVillage 的 P50 为 21.0 µs、568 B，SaveTasks 同一实例 19.8 µs、552 B。每项 60 次均为 0 次 SELECT、0 次业务 DML，仍调用 BEGIN IMMEDIATE 和 COMMIT。没有证据表明每个 Tick 都触发无变化持久化。连接计数来自 LocalPackages/com.oathx.sql/Runtime/SqlDatabase.cs:26–39、208–244，commitTicks 指成功执行 COMMIT 的墙钟时间，包含等待和调度，不等于纯物理磁盘服务时间。INSERT、UPDATE 等计入 writeCount，事务控制命令不计，导入阶段另含 DDL。未改变回滚日志、同步设置或 100 ms 争锁等待。

### 写入对照与归因限制

独立空库的 ControlInsert 每事务一条短 INSERT，ControlMulti 每事务分别将真实 explore、growth、blacksmith 序列化为三条 INSERT。第 41 章单条 P50 2.224 ms、P95 114.387 ms，三条 P50 6.277 ms、P95 121.583 ms。第 113 章三条最大 2474.364 ms，**同一样本** COMMIT 2357.780 ms。页扩展、日志同步和进程调度都可能影响结果。对照库无产品索引、只追加数据，工作负载与真实 UPDATE 有差异。不能据此解释具体 Player 长帧或直接改成异步提交。建议先将真实事务按调用者和活动域标记，同一主机无构建及高磁盘负载时复测。只有原始帧和提交跨越同一时间窗、同条件重复证明阻塞时，才评估独占连接线程。禁止用关闭 FULL 同步、提前发布奖励、并发写同一连接、回调跨线程等待或吞掉失败来改善指标。

## 主城、NPC 和自动生产

1. **逻辑时钟**。GamePlugin.cs:71 → XEntityManager.Update → Home/HomeEntity.cs:102、133–136 每次迭代已初始化的 actors.Values，可能含隐藏或不在画面的角色。Actor/ActorEntity.cs:125–145 对未初始化、停止、无移动任务及零输入有早退。这里遍历的是场景 Actor 集合，不能把存档已招募人数直接等同每帧执行完整寻路的人数。ActorShape.cs:141–144 只在启用时于 LateUpdate 刷新表现并更新当前动作状态。逻辑推进独立于 Shape 可见性。不得通过停掉离屏逻辑跳过真实到达、等待或消耗。
2. **主城投影**。HomeRuntime.cs:72–76 → HomeVillageRuntime.cs:101–132，每次先 RetireRoutes，再 ShowVillage，再处理导航、派遣、税收、交易、旅店、医院。HomeInnRuntime.cs:46、58 和 HomeHospitalRuntime.cs:53、68 都在撤销路线和 Tick 时分别调用 Capture…Visits().ToDictionary。HomeScene.cs:628–639 还分别取数组。HomeVillageEntity.Inn.cs:17、.Hospital.cs:17 都用 Select(VillageCopy.Copy).ToArray。第 113 章旅店一次带索引投影 4480 B、医院 2800 B，裸数组分别 3520 和 2176 B。固定部分为 2 × (4480 + 2800) + 3520 + 2176 = 20256 B。若每秒完整推进 60 次，对应约 1.16 MiB/s 的理论流量。额外闭包、RemoveWhere、Keys.ToArray、条件扫描、UI、采样器均未计入该推算。HomeInnRuntime.cs:73–76 还会针对非服务中的访客查询税收和医院列表。原路径同步 FireEvent 可能改变数据，优化不应盲目跨事件复用旧快照。
3. **派遣与寻路**。HomeRuntime.cs:518 → HomeScene.CreateActorDefinitions:468–488 是 CaptureDispatches 唯一业务调用点。第 113 章每次 170,664 B、P50 0.651 ms，影响主城角色初始化。实际 HomeExploreDispatchRuntime.cs:45–130 使用 HomeVillageEntity.cs:1446 的 CaptureRoutes，生成仅含英雄、派遣身份和阶段的元组数组。真正派遣或返程仅在缺少路线、身份或阶段变化时调用 CalculateActorRoute，出发可能拼接两段。HomeScene.cs:592–607 每次生成 NavMeshPath，返回 corners。未发现此路径无条件每帧重新寻路的证据。HomeScene.LateUpdate:1040 和 HomeNpcSelection.Refresh:79 逐项做距离和可见性测试，仅状态变化时激活效果。导航次数和 Spine CPU 仍需运行时标记核验。
4. **派遣观察**。Explore/ExploreSystem.cs:253–283 按 WaitForSeconds(0.1f) 推进区域、号角、随机事件与派遣，先汇总铁匠预约的忙碌英雄，变化后发进度与村庄通知。每轮都发送 ExploreMapPresentationChanged。ExploreEntity.Dispatch.cs:15–55 先检查到期、暂停、席位，再遍历配置。Eligible:291–310 逐候选检查旅店、医院、墓地、税收和健康状态。ReadHealth 已取得最大生命，再次 ReadMaxHealth 会重复计算。HomeVillageEntity.cs:571–584 已在候选创建前调用 NeedsDispatchUpdate，不能将每轮都计为写库。
5. **服务与生产**。Hospital/HospitalSystem.cs:365–389、Inn/InnSystem.cs:449–470 活跃时每轮构造 WaitForSeconds(0.1f)，有帧边界和 timeScale 影响，不保证整 10 Hz。医院与旅店分别在 HomeVillageEntity.Hospital.cs:52–64、.Inn.cs:50–61 先复制 Hospital + Building + Daily 或 Inn + Building + Dispatch + Daily，再走规则 Advance，返回 false 即丢弃。HospitalEntity.cs:398–425 和 InnEntity.cs:328–375 检查生产、付费截止时间、排队和英雄状态。旅店还可能修改派遣 stamina。实际生产、截止和等待状态可能同时变化，不能仅靠 UI 倒计时或窗口是否可见决定是否执行。
6. **无变化时钟**。HomeVillageEntity.Dungeon.cs:177–203 每帧检查 idle，未过整秒或达到上限时直接返回，按秒独立 Preview，到上限或生命周期边界且 throughMs 变化时 Commit，其他提交也会携带 previewIdle。Shop/ShopSystem.cs:104–110 使用 WaitForSecondsRealtime(1)，HomeVillageEntity.cs:811–835 检查市场、配额、过期挂单到期后才建候选。HomeEquipmentPurchaseRuntime.cs:65–78、105–120 在 Recall 和 Tick 都查订单，无订单时提前退出。保留原 NPC 到达、支付、等待、任务观察和回收顺序。
7. **英雄全量刷新**。HomeVillageEntity.cs:1603–1620 在持久提交前执行 InitializeGrowth、AdvanceEarnedExperience 和 MigrateHealth，成功后恢复建筑与全体英雄。HeroCollectionEntity.cs:74–87 保留实例，逐个 Restore。HeroEntity.cs:61–100、105–127、153–161 中 ReadHealth、ReadMaxHealth、ReadHealthPercent 合计可让每个有效英雄在 Restore 内走四次最大生命计算，加上 MigrateHealth 的一次。实际每次都会进入 BlacksmithEntity.cs:546–626 创建技能列表、装备数组、装备副本、ID 数组、修饰符等。持续读取血量时有机会改为专用标量。即使普通经济事务只写一条 SQL，也仍有上述成本。
8. **表现与对象所有权**。HomeHospitalWorldView.cs:118、149、185、205、211 及 HomeInnWorldView.cs:110、154、174、180、195 显示和撤销时实例化、销毁气泡与字幕。对象创建发生在请求或状态变化边界，LateUpdate 追踪位置，不能将每一处 Instantiate 解释为每帧调用。检查了 ActorShape.LateUpdate、HomeScene.LateUpdate、服务 Runtime 与派遣寻路，不能据此断言其他组件无 GetComponent 或 Spine 问题。

## 战斗与回放

- Battle/BattleEntryEntity.cs:143–193 从已验证的部署顺序解析实际英雄和装备属性，固定战用 FightResolver.Resolve，随机事件需有效事件身份及税率。FightRuleSnapshot.cs:92–114 按关卡筛选阵列并冻结所有 play 及必要配置。FightConfigCopy.cs:6–48 缓存属性列表，但逐属性反射 GetValue/SetValue，值类型会装箱，列表会复制。FightResolver.cs:50–94 将成员投影为带实例 ID 的战斗队列，后续按 attemptId 驱动规则。BattleDeploymentEntity.cs:285–293 换位后重新解析及捕获，后续优化需保持规则版本、实例 ID、顺序、浮点行为和每目标效果一致。
- FightRuntime.cs:327–344 创建播放副本，PrepareLocal 将当次输入从原报告转移给运行时。FightReport.cs:119–148 使用 VillageCopy.Copy 后处理旧版缺失的演出，按序遍历。FightRuntime.cs:355–374 创建独立战斗场景和分路房间。完成时第 162 行再次 Capture，CaptureFinishedReport:306 和 ShowResult:324 在消费边界还可能再次复制。正常固定战结算 HomeVillageEntity.cs:843–915 校验收据，授予、写入、成功后再更新调用方。具体单场复制次数与报告生命周期应以实际路径标记为准。
- 第 113 章 20 份报告中 12 份 JSON，合计 2,082,346 B。8 份压缩归档，合计 36,572 B。两者约占 2,592,768 B 文件的 81.7%，这是磁盘字节比例。Home/Storage/MiniwowStore.Reports.cs:69–128 按内容归档并保留稳定引用，第 135–147 行按需查询和解码。日常查询不加载全部历史。读取同一最大 JSON（264,076 B）用相同 SQL 取 BLOB 的 P50 为 0.238 ms、529,088 B。完整 Report 为 14.884 ms、4,092,680 B，P95 22.582 ms，P99 29.488 ms，每次均一条查询。已解码后 CapturePlayback 为 3.576 ms、605,320 B。第 41 章最大 JSON 更大（369,008 B），Report P50 却为 10.527 ms、4,863,384 B。这支持优先查反序列化、解码与复制，尚不能由字节数推算耗时。各组独立测量，不能将中位数叠加成真实播放帧。
- BattleNumberPresenter.cs:284–351 按类型复用空闲队列，缺实例再创建，禁用时 Clear。BattleLaneView.cs:629–630 每房间生成背景并收集 Renderer，若干 GetComponent 在命中、死亡、模型变更等事件上，不能按每帧计。FightRuntime.cs:167–197 关闭房间、UI、引用并异步卸载场景。BattleLaneView.cs:1674–1682 释放并销毁 RenderTexture。需在连续战斗、跳过、重播、退出后等待异步卸载，再核对场景、相机、RT、材质、骨骼资源和订阅。仅凭清理路径不能判定已释放或排除泄漏。长期保留历史报告行是磁盘策略，删除前必须证明无活跃、恢复中和历史业务引用。

## 分级问题与验收条件

下列收益均按相同检查点的临时分配实测值或其条件上限表述。建议验收阈值用于同输入、同编译、同环境的重复检查，不承诺整帧等量获益。当前未证实本专题存在 P0 数据损坏、越权写入或持续性内存泄漏。任何优化若改变扣费、到账、持久化、任务观察、战报复现或恢复语义，均按 P0 回退该优化。

|编号、级别与系统|现象、证据与代码位置|方案与预期收益|难度、风险和依赖|回归验收|
|---|---|---|---|---|
|SQL-H01 P1 主城服务|HomeVillageRuntime:108–132、HomeInnRuntime:46/58、HomeHospitalRuntime:53/68、HomeScene:632/636。固定六次重复投影第 41/113 章合计 20256 B|撤销路线前先判空。按 ID 读取标量与阶段，以不可变小记录或调用者私有缓冲迭代。无变化目标消除这些数组和字典的分配|中。同步到达事件可能重入。依赖在每次状态发布或消费者重入时重新读取，不可直接交出 Entity 字典|同档模拟六次读、稳定待机、移动、医院到达与旅店离开逐帧对比。路线撤销、互斥、补偿、讲话和字幕一致，复测投影分配及每帧 P95|
|SQL-H02 P1 英雄及装备|HeroEntity:61–122、153–161、BlacksmithEntity:546–626、HomeVillageEntity:1603–1620。有效英雄每次恢复最多四次构建完整属性，另有提交前校正|按一次读取的最大生命计算当前值和百分比，在数值层复用同一份基础与加成规则。稳定目标每人每次 Restore 只计算一次上限，最多消除三次重复完整属性构造|中高。依赖职业、雕像、庄园、星级、装备词缀及生命上限的严格一致。避免跨提交缓存失效|逐英雄对比死亡、百分比取整、满血、装备变更、升级、恢复、派遣 80% 边界和战斗开场，保持收据和失败回滚|
|SQL-H03 P1 自动生产与扣款|HomeVillageEntity.Inn:54、.Hospital:56 在判断变化前复制。第 113 章仅 Inn+Dispatch 和 Hospital+Daily 的简化候选已分别 31368 / 13616 B。InnEntity:534、HospitalEntity:574 对未到生产时间早退，但其他访问逻辑仍继续|保留 0.1 秒原始观察节奏，先对真实到期、可请求、等待原因与库存条件进行只读判断，按确认修改的业务域建候选。减少无变化候选，不能跳过已付截止|高。依赖任务、税、出征、恢复、暂停、补给、材料及自动开关。避免重复实现生产规则|逐秒核实际产出和工作 ID，材料不足、库存达标、恢复、离线、重启、首餐、倒计时和停止时不漏补、不重扣。稳定无变化不能增加 SQL 写入|
|SQL-D01 已排除，旧档首次迁移|MiniwowStore:156–204、272–306。第 41 章首次导入读取 474009984 B，1.586 s，多个 JSON 树及回读恢复|开发阶段不优化，不纳入验收，保留历史测量|高。依赖历史缺省字段、类型、顺序、整数精度、字节级战报校验和中断恢复|校验所有章节及付费中断输入，版本拒绝、坏库拒绝、迁移中断、重复启动、摘要和三键完全一致。以同输入重复冷进程分配下降作门槛|
|SQL-D02 P1 同步提交长尾风险|SqlDatabase:208–244、MiniwowStore.Ledger:31–64。持续写入对照中 ControlMulti 113 第 52 号 2474.364 ms，其中提交 2357.780 ms。此证据为并发压力，未确认实际经济长帧归因|先做逐事务计时并与原始帧关联。减少无变化写、已在单受理内的重复序列化。若真实提交阻塞稳定重现，再单独立项验证唯一写者线程|高。依赖正式游戏环境的争锁、持久性和线程所有权。独立线程无法消除磁盘时延，同步等待仍阻塞帧|低负载和受控并发各测同批实际交易。报告 P50/P95/P99、最长提交、失败恢复。不得提前发布、跨受理合并、改同步等级或改变任务时序|
|SQL-D03 P2 探索域|MiniwowStore.Fields:222–223、.Ledger:103–107。第 113 章单域 141756 B，JSON 构造 1326472 B，2.237 ms|按实际写入频率优先试算英雄派遣与事件分表，单次更新只同步变更行。潜在减少本次整域序列化的一部分|高。依赖正式迁移版本、稳定 reportId、事务一致性和生成器同步|出征、返程、暂停、狩猎、随机发现、搜索退役、奖励恢复前后账本与战报引用一致。比较每次写入字节、DML 数及尾延迟|
|SQL-B01 P2 战报恢复与复制|MiniwowStore.Reports:135–147、FightRuntime:162/308/324/341、FightReport:119–148。113 最大 JSON 解码 P95 22.582 ms，播放冻结 605320 B|给同一回放建立明确的只读报告所有者，审核每个副本是否需要可写隔离。若能消除一次同尺寸重复播放副本，上限约 0.58 MiB|高。依赖旧版动作补齐、阵容编辑、结算和报告所有权。禁止将原始可变报告共享给 Widget 或做无限缓存|相同身份、规则、逐动作和逐目标效果完全一致。验证重播、跳过、两次连续结算、防重、退出和 RT/场景释放|
|SQL-H04 P2 主城初始化|HomeRuntime:518、HomeScene:487、HomeVillageEntity:546。第 113 章一次派遣深复制 170664 B。常态使用 CaptureRoutes|核对创建角色只需字段，缩减一次性投影。优先级低于逐帧重复投影|中。依赖完整返程位置、旧档缺失和正在狩猎状态|校验进城、重进、暂停恢复各位角色真实位置和出现顺序。不得变更战斗归属|
|SQL-D04 长期容量观察|MiniwowStore.Reports:69–128 只归档，113 章战报约占库文件 81.7%，但普通热重开仍为 9.041 ms|2026-12-23 用户确认暂不优化。第 113 章样本 20 份均有引用。保留现有归档与按需读取，后续容量复查时对比文件大小及无引用数量|高。依赖跨业务持久引用、备份与恢复。不得按时间或数量直接删除|同一活动数据控制战报规模，比较启动和普通事务，全部可回放身份仍存在，备份恢复校验通过|

## 复现与交接

从 Miniwow 根目录使用 pwsh 7，需原机受保护的历史检查点和 Unity 对应的本机 Bee 引用。脚本自动生成 D 盘独立工作目录。不要将原始检查点、测试数据库或导出的个人资料放入本目录。所有测试独占自己的进程与连接。测试写入期间不要同时运行需要稳定基线的 Editor 或 Player 采样。

~~~powershell
Set-Location tools/performance/audit22/sql
$target = "run-" + (Get-Date -Format "yyyyMMdd-HHmmss")
python -B run.py $target
python -B verify.py $target
~~~

run.py 始终从已核对的历史清单读取固定来源，验证后用 tools/save-db/save_db.py 的 stage 与 backup。原始第一轮脚本留在 run-20261222-181145/run-original.py 供检查，重新测量使用当前入口。复核用 verify.py 独立重读日志并复用相同最近秩函数。其自检不代替其他人员的独立验收。


## 追加实测 · 相邻合法检查点的同步事务

**结论补充**。同一第 41 章领奖输入，真实 HomeVillageEntity.Grant 在热进程的单次分配为 315,864 B，其中整个英雄集合执行一次 Restore 可单独复现 205,376 B，MigrateHealth 可单独复现 51,344 B。两处合计相当于本次 Grant 的 81.3%。这是同输入独立方法的可解释量级，未通过嵌套计数器逐字节归因。按原玩法规范优化生命读取和数值复用，比继续只缩小奖励候选更值得优先做。

### 方法

- [第一轮](replay-20261222-182511/summary.csv) / [复测](replay-20261222-182707/summary.csv)，分别保留 [逐条计时一](replay-20261222-182511/samples.csv) 和 [逐条计时二](replay-20261222-182707/samples.csv)、[盘与 CPU 一](replay-20261222-182511/host.csv) 和 [盘与 CPU 二](replay-20261222-182707/host.csv)、[长尾关联一](replay-20261222-182511/tails.csv) 和 [长尾关联二](replay-20261222-182707/tails.csv)。两轮 7 + 3 组，每组导入真实父检查点，完成双镜像备份，向 12 个新目录分别恢复。每个副本只用于一次受理，关闭并重开后将村庄与任务的完整当前 DTO 序列化结果和子检查点按相同类型归一化后的结果作逐属性深度比较。开场值、完整性、外键、战报摘要、隔离身份与源文件哈希另验。120 份均通过。两轮使用同一批客户端源码和当前配置，计时不含恢复、导出与对比。
- 复用 GamePlugin.ReadConfigFiles 的 Config 类型、GetName、GetData 与 readonly 字段规则，直接从导出 bytes 加载。离线单独注册 ExploreEntity 到 Oathx 的实体字典，避免 XEntityManager.AddEntity 在 Editor 的 Time.frameCount 日志触发原生 Unity 调用。用已导入活动数据建立建筑和英雄投影，跳过 Home 初始化对时钟和市场的推进。仅隔离编译版每次 Open 重读 MINIWOW_SAVE_DIR，保持原身份校验和锁。临时标记只在导入记录阶段时间及分配。首次预检缺 ExploreEntity 的失败留在 [失败日志](replay-20261222-181738/grant41-replay.log)，未纳入任何统计。
- Grant 测量直接输入真实已完成未领任务的当前配置，调用正式 Grant，再次调用检查防重。它包含规则、候选、同步提交和权威英雄投影刷新。未执行 UI、任务系统其余观察或演出。SaveDelta 只将相邻记录发生变化的真实字段交给正式 MiniwowStore.SaveVillage，**仅测存储层**。父子之间可能包含多个实际操作，不能推断游戏中原本只有一笔事务。后续未同步的任务进度单列 SaveTasks。两组的业务范围不同，不可相互替代。
- 每组前两份为预热，余 10 份取最近秩，故 P95/P99 均等于最大值。投影和规则微基准另预热 5 次、采 60 次。原日志保留全部预热。每项组名对应同名 json 的原日志路径、父子哈希、具体字段、备份及每份恢复副本的验证结果。

|阶段与实际范围|轮次|P50 ms|最大 ms|最大样本中 COMMIT ms|B/次|查询 / 写/次|数据库增长 B|
|---|---|---:|---:|---:|---:|---:|---:|
|41 章 63826 Grant|一|3.443|390.021|216.084|315864|0 / 3|0|
|113 章 64220 Grant|一|3.713|111.706|110.565|323544|0 / 3|0|
|两章重复 Grant|一|≤0.0003|≤0.0005|0|0|0 / 0|0|
|1 章 101001 结算 SaveDelta|二|5.752|7.486|2.822|1242144|1 / 6|57344|
|1 章随后 SaveTasks|二|2.211|2.849|2.542|1856|0 / 1|同上合计|
|20 章装备变更 SaveDelta|一|3.127|4.826|1.921|64168|0 / 6|4096|
|20 章随后 SaveTasks|一|1.946|2.804|2.489|1856|0 / 1|同上合计|
|20 章派遣、治疗、领奖联合差异 SaveDelta|二|4.569|5.406|3.669|698632|0 / 8|40960|
|41 章签到 SaveDelta|一|2.916|3.359|2.409|7392|0 / 4|0|
|41 章庄园受理差异 SaveDelta|一|1696.499|5382.385|4496.375|176656|0 / 4|16384|
|同一庄园输入、同一写入域|二|3.455|109.931|2.116|176656|0 / 4|16384|

第一轮 joint20 直接传入子检查点完整 explore，其中含已恢复的历史动作，触发重复冻结。该路径为测量夹具扩大了业务范围，错误地引入了 8 次查询、16 次写、22,826,024 B。保留作负对照，不能当成产品表现。第二轮先断言 explore 只有 dispatches 变化，使用 Fork 保留现有活动态，替换真实变化的派遣集合，验证同一子检查点的全部值一致。其余案例与第一轮的字段处理一致。已更新当前脚本，第一轮源码封存在该轮文件夹中。

历史第 41 章领奖的 343 → 6 条写是历史完整窗口。当前直接调用 Grant 得到 3 条写，包含资产变化、领取收据和任务状态。仅凭这个子范围不能声称当前 UI 窗口只有 3 条，或再次从 6 减到 3 条。重复调用净增为 0。第 113 章 748 任务下仍为 3 条。增长主要落在候选中的收据复制。

### 长尾和磁盘竞争

同一庄园输入第一轮 10/10 超过 500 ms，7/10 超过 1000 ms，最长样本 i=5 中 COMMIT 约占 83.5%。该区间内 10 个 PDH 半秒观测点，D 盘逻辑卷 Avg. Disk sec/Write 折算 244.49–413.34 ms，瞬时队列最高 5，整机 CPU 最高 11.01%。第二轮 0/10 超过 500 ms，3/10 超过 100 ms。复测最长的 109.931 ms 中 COMMIT 仅 2.116 ms，剩余时间还包含取锁、写日志、序列化、语句准备和线程调度。这说明同一写入量可以出现几个数量级的墙钟差异。PDH 观察的是整卷和整机，按完成采样的时间戳匹配，计数区间可能跨操作边界。无法据此识别是哪一个外部进程造成延迟，更不能将 5.38 秒描述为游戏帧。对出现长帧的 Player，应串联事务 ID、Begin、各写语句、COMMIT、主线程等待和帧号再归因。

### 迁移分配拆解

[分段数据](replay-20261222-182511/stages.csv) 对第 113 章 64220 的父检查点记录一次导入及载入共 420,187,288 B、1,384.31 ms。村庄写后比对区域 roundTripVillage 单项 172,161,360 B、300.31 ms，约占总分配 41%。其余主要来源为原文 JObject.Parse 68,467,152 B、ToObject 45,882,400 B、期望值序列化 38,561,024 B、恢复报告 38,260,896 B、冻结报告 35,351,784 B。SQL 写字段环节 3,541,040 B、9.42 ms，不含后续 COMMIT。这些是按源码切点相邻计数器做差的累计分配，含首调与被调用方法。显示了可能造成托管堆扩张的瞬时压力，无法用来拆分某个 Editor 峰值。优先做等价性双跑的流式校验研究，严格保留数值精度、可选字段、顺序语义、故障前不发布的保证。

### 投影与固定战复算

第 41 章 Grant 输入，组合重跑两次带索引旅店和医院查询、各一次裸数组投影，测得 20,256 B、P50 6.8 µs。CaptureRoutes 752 B、0.4 µs，CapturePendingTaxes 224 B、1.1 µs，NeedsDispatchUpdate 在当前档、未暂停、无预约表参数时为 5,984 B、23.3 µs。实际轮询掩码的 CandidateHospital、CandidateInn 分别 17,600 B 和 35,976 B，按每秒各十次推算是 535,760 B/s 的准备量，需依实际调度修正。两者还未含规则执行。英雄页数据 HeroCards 373,112 B、429 µs，EquipmentView 63,664 B，招募 CaptureCallView 12,672 B。Hero/HeroCard.cs:144–177、192–198 为所有配置角色构建当前与下一星属性、技能及所有星级技能数组，库存已共享一次副本。SQL-H05 **P2** 建议在英雄页实测确认重复刷新后，将详情专用投影移至选中边界，减少这些数组和重复属性构造。难度中，依赖锁定英雄预览、升级、词缀、部署、上限与阵容改变后的失效通知。验收比对全部角色的排序、头像、红点、属性、装备和技能，不允许裁掉未拥有角色。

[第 1 章复算](replay-20261222-182707/battle1-replay.log) 以场次 101001 的历史三路三名参战者、当前配置及出发前装备为输入。第 2 版规则，冻结输入 FightRuleSnapshot P50 5.626 ms、P95 6.429 ms、946,152 B，FightResolver.Resolve 0.950 ms、P95 1.172 ms、217,896 B，CapturePlayback 0.948 ms、P95 1.143 ms、218,568 B。三者分别测量。传入历史身份后，FightResolver.cs:94–95 转入 Legacy.cs:38–59，旧算法自行生成新 attemptId。最后一次重算与存档合并后的 56 条顺序动作深比较通过，胜负相同。阵型比较有三处差异，均为 hero.displayHeight，见 differences 行。Legacy.cs:85–90 从当前模型配置取展示高度，未验证旧版配置是否改变。**不能据此签收画面或全字段完全一致**。正式回放仍以存档的冻结数据为准，重算结果未写入。SQL-B02 **P2** 建议先追踪生成规则副本时的全表扫描及反射逐字段装箱，试验按动作实际依赖冻结。单次优化空间上限为上述冻结阶段成本。难度高，依赖配置版本、重排复用、旧战报及 IL2CPP 反射约束。验收需对固定、随机、派遣和副本分别对比逐目标结果、时序、表现及结算，不得改动原报告。

### 追加实验复现

~~~powershell
# 在 tools/performance/audit22/sql 中，用当前修订版运行。
python -B replay.py 12
python -B replay.py 12 battle1 joint20 manor41
$runs = Get-ChildItem -Directory -Filter "replay-*" | Sort-Object Name | Select-Object -Last 2
python -B verify_replay.py $runs[0].FullName $runs[1].FullName
~~~

最后一条校验最近两次成功运行的目录。原始两轮 verify_replay.py 已逐条比对 6,590 + 2,920 条样本、各分位数、SQL 计数、输入链、恢复断言，核实客户端源码哈希一致，并生成 tails.csv。该工具使用独立的分位数实现，属于方法自检。其他人员复核见专项总报告。
