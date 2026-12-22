# Miniwow 本地存档与内存专项 · 2026-12-22

## 交付边界

客户端已接入本地 SQLite，保留 Oathx Entity、原菜单和业务事件。工作区保留用户原有修改，未提交，未启动章节工单。个人存档没有切换。运行个人工程进入游戏将触发首次自动导入。Android 已验证构建和包内依赖，按约定暂缓设备运行。

- [架构、来源、版本和开发规则](README.md) · [63 个根字段](FIELDS.md) · [76 类对象的 830 个 JSON 属性](contracts.csv) · [内存隔离与生成检查](../save-memory/README.md)
- [检查点与双备份](../save-db/README.md) · [工具盘点](../../outputs/save-db-20261222/inventory-final.csv) · [Miniwow 规范](../../skills/miniwow-project/SKILL.md) · [框架包来源与复现](../../client/LocalPackages/com.oathx.sql/README.md)
- [项目检查](../../outputs/sqlite-save/verify-fixed.json) 通过，525 个手写文件，0 错误，304 项 review 提示。可空历史字段等须保持缺失语义，详见内存说明。共享开发引用存在 196 项漂移，保留原基线。MW-005 等工单只读查询，游戏不连接资源库。

## 个人档与迁移

Windows Editor 原生键共 7 项。完整命名空间两份原始导出分别保留在 client/Library/MW-DB-20261222/original.reg、%LOCALAPPDATA%/MW-DB-20261222/original.reg。两份导出和复查导出的 SHA-256 同为 86AD2BE692B2753E85CA0F5C831815B2A2F826A1A883C69A4B2DE681B2F87866。[保护复核](../../outputs/sqlite-save/protection.json) 同时检查独立 Player 命名空间和正式目录。不得将私有导出、完整业务账本及测试数据库提交到仓库。

|游戏键|有效载荷|SHA-256|
|---|---:|---|
|home.homeentity.village|234290 B|6ad8ce349c03cb12ab2a3e473f0fd38c1056918f517dd1b762e3846bd6d05a96|
|task.taskcollectionentity.chapterid|1620 B|2926b74759555107b544bae719a9a3bc36e057c1ea0793526984bf3bbb123d11|
|home.homeentity.opening|DWORD 15|972b8373b897c65c4f631c6bdf2443d0d817a88f224b54d8e593fdcf32488d60|

表中为原生值的字节数及哈希。两个 Binary 值各包含一个末尾零字节，去掉该字节后的 UTF-8 JSON 分别为 234289 和 1619 B，见 [输入指纹](../../outputs/sqlite-save/frame-inputs.json)。另外四项为 Unity 画质 DWORD 和三个会话、云标识 Binary，只备份不迁移。

原档第 15 章、42 项任务、5 个派遣均 Home、5 名旅店访客均 Waiting 且未付款。没有医院访客、待确认招募、竞技场或高塔待结算。首次迁移副本逐项比较 57 个已有村庄属性、完整任务与开场，4 份历史内容共 212965 B，正常加载的最近战报及随机事件完整战报引用均空。导出完整还原，未发奖。

[历史档核验](../../outputs/save-db-20261222/history.csv) 共 10 份合法输入，覆盖 1、10、15、20、21、27、40、41、112、113 章，包括已接受随机事件、派遣、治疗、已扣款待确认招募。原始哈希和转换证据保留在 [章节](../../outputs/save-db-20261222/chaptersA) 和 [状态](../../outputs/save-db-20261222/statesA)。第 27 章原始严格比较失败，重开后按原路径和当前 DTO 默认字段逐项复核通过，新增 109 项默认值。第 1 章新增 10 项。没有把初次失败计作严格通过。扫描 2521 份不同输入未找到付费号角待确认样本。

## 故障与一致性

|检查|结果与证据|
|---|---|
|空库、重复启动、旧档、坏档|[空档](../../outputs/sqlite-save/blank-empty-639335275716736815.log) 建村后重开。畸形 JSON 拒绝发布，替换正确输入后可重试。删除副本村庄记录造成标记不一致时拒绝打开。|
|迁移进程异常退出|[强杀日志](../../outputs/sqlite-save/interrupt.log) 在临时库已有写日志及主库刚改名发布时分别终止子进程，两组各重开两次。完整性、三键、报告数、输入哈希通过。孤立临时文件未被选为正式档。|
|余额、锁、写入和提交失败|[原始断言](../../outputs/sqlite-save/livecopy-test-639335275839972338.log) 包含余额不足、第二连接持锁 5、写后触发器 1811、延期外键 COMMIT 787、唯一冲突 2067。核对未发布候选、回读资产和收据、任务联合提交及重启。故障在隔离存储层注入。|
|断电模拟及升级|[用例](StoreChecks.cs) 在已产生回滚日志的事务内退出进程，重开原字段相符。移除 v2 索引并设回 v1 后重新升级，重开继续通过。进程终止测试未模拟硬盘硬件故障。|
|备份还原|[工具测试](../../outputs/save-db-20261222/tool-tests.txt) 5 项，含 WAL 在线一致性、标识隔离与篡改检测。[框架测试](../../client/LocalPackages/com.oathx.sql/Tests~/host-20261222.txt) 44 项断言。实库还原另见高塔续播。|

## Windows Editor 实际业务

同一机器、Unity 2022.3.61f1，使用隔离项目 D:/MWBuild-20261222/client，companyName 改为 MWStorageIsolated。旧版来自实施前工作区，保留当时 14 份本地脚本改动。新版从交付工程复制。每次新进程只用新目录，旧版在独立公司名下写 PlayerPrefs，新版使用 MINIWOW_SAVE_DIR。没有操作个人会话。通过真实系统事件、Entity 入口、控件和世界更新执行，未做全路径鼠标点击验收。

- [主城](../../outputs/sqlite-save/after-markers.log) 主城左右移动、英雄、布阵、六个筛选、旅店、商店、自动生产均进入实际运行流程。医院 77101 生产计数从 2 到 7，旅店 77111 从 6 到 11。探索区域 1 材料不足的结果为 Unavailable。
- [装备与派遣](../../outputs/sqlite-save/after-trade-markers.log) 角色 133 预订时余额 499512，实际成交后 499399，装备 13 换成 2，配方 110003。新旧同样扣款 113。派遣 126、134、145 初始 Moving，176 初始 Executing，终库四人原派遣身份保留且均 Home，事件收据 70 到 82。首次界面读数已经回家，无法据此定位单帧归程成本。
- [第 20 章重启](../../outputs/sqlite-save/after-recovery-markers.log) 从已迁移的治疗中数据库在线复制后重开。129 的原访次 Healing 到 Complete，恢复 1009，生命从 1797 到 2806，治疗数 13 到 14，收据从 0 到 1，钱包 498119、药 77101 数量 20、医院营收 650 均未再扣加。
- [第 41 章](../../outputs/sqlite-save/after-late-markers.log) 医院、庄园、竞技场、高塔均已打开。区域 6 由 53 升至 54，材料 83101 从 1 到 0，重复请求 Stale。任务 63826 两次请求后数据库只有 1 份收据，状态 2。挑战后保存 tower:154。
- [独立重启](../../outputs/sqlite-save/resume-markers.log) 由同一次已提交快照生成两份镜像，哈希 145dc18d7080186e87bcb68cabb45ed4ae37f766e2f6cce8382122adef84ac43。恢复副本后任务保持已领，高塔续播，实际 Skip 控件触发结算。楼层 10176 到 10177，版本 154 到 155，pending 清空，胜利记录为该次身份，重复提交被拒绝。[416 帧](../../outputs/sqlite-save/resume.json) 记录 0 次完整快照、0 次查询、7 条写语句、5 次 section 序列化，COMMIT 累计 6.8826 ms。



主城自动派遣另有新出发证据。角色 125、129、133、139 的原始阶段均为 Home，终库四个 dispatchId 均为新值，129 进入 Moving，其余三人 Departing。出发和离线回城使用不同合法检查点。[逐库断言](ledgers.py) 与 [运行日志](../../outputs/sqlite-save/ledgers.log) 核对正式交付脚本产生的隔离数据库，包括逐份战报摘要。

## 方法测量

[原始基准与汇总](../../outputs/save-db-20261222/candidate) 来自同一 Unity x64 Mono、同一份三键副本、每项 60 次。使用开发前实际程序集和本次离线编译程序集，哈希及输入见各组 inputs.json。独立 Mono 测量排除 Unity 原生偏好入口。旧 32 位测量仅留档。下表为中位数，分配按字节。

|方法|原版 ms|新版 ms|原版 B|新版 B|解读|
|---|---:|---:|---:|---:|---|
|Count 连续 10000 次|0.0790|0.1360|0|0|零分配，耗时增加|
|ActivityCandidate 对照 Core|0.8893|0.0010|386368|2344|减少 99.39%|
|CaptureActivity|0.8639|0.2478|386368|54832|减少 85.81%|
|CaptureEquipment|0.0136|0.0008|8888|2104|减少 76.33%|
|完整诊断 Snapshot|16.0080|16.0413|8179264|4427408|按需还原历史，未加速|

[九种写入范围](../../outputs/sqlite-save/domains.csv) 的候选准备分配 2344 到 6496 B，相对原统一候选减少 98.3% 到 99.4%。这些是不同修改范围的准备成本。完整 UI、所有查询及序列化均不承诺下降 90%。

[60 次单道具交替写入](../../outputs/sqlite-save/transactions.csv) 按样本号、总 ticks、COMMIT ticks、频率、线程分配、查询、写语句排列。每次 4504 B、0 查询、1 条 DML。[分位数](../../outputs/sqlite-save/timings.csv) 由每个样本单独减去提交时间后排序。

|单次操作|P50 ms|P95 ms|最大 ms|
|---|---:|---:|---:|
|含 COMMIT|2.3945|3.3220|3.4042|
|COMMIT|1.9103|2.8362|2.9679|
|其余准备和执行|0.4633|0.5095|0.5620|

[历史规模测试](../../outputs/sqlite-save/history-cost.csv) 每组预热 4 次后采 30 次。第 1、20、113 章的活跃账本也随进度变化。控制变量组使用隔离 Replace 往返第 113 章并恢复原始三键，保留不可变战报。逐表核对除 reports 外完全相同。4 份 212965 B 增至 24 份 2331883 B 后，奖励候选均为 3072 B，P50 从 0.0080 到 0.0139 ms。未修改候选进入事务，0 SELECT、0 DML，仍有事务边界成本。显式解码同一份 67202 B 战报每次 1 次查询，P50 从 2.3471 到 4.5645 ms。测量受并发工作负载、JIT 和磁盘缓存影响。没有将扩档前的启动计时计入 24 份组。

## 连续帧

[各阶段统计](../../outputs/sqlite-save/frames.csv) 含 FPS、P50/P95/P99/最大帧间隔、超过 33/50/100 ms 帧数、主线程均值、累计和单帧峰值分配、GC 次数、托管内存均值及峰值。[整段数据](../../outputs/sqlite-save/overall.csv) 与 [输入哈希](../../outputs/sqlite-save/frame-inputs.json) 可由 frames.py、metrics.py 重算。原始文件为同目录各组的 -frames.json 和 -markers.log。ProfilerRecorder 记录 Main Thread 和 GC Allocated In Frame，GC.GetTotalMemory(false) 采托管堆，GC.CollectionCount(0) 做差。帧间隔来自连续 Editor Play 帧的实时钟，包含编辑器和后台调度，不等同设备 GPU 帧。

|检查点及场景|帧数 旧→新|平均 FPS 旧→新|P95 ms 旧→新|总分配 MiB 旧→新|GC 旧→新|托管峰值 MiB 旧→新|
|---|---:|---:|---:|---:|---:|---:|
|个人副本主城及页面|794→775|11.55→11.19|200.04→200.10|1121.39→533.40|9→4|813.72→765.75|
|第 15 章装备交易|745→711|11.54→11.04|199.18→200.21|2939.68→861.57|23→7|828.84→839.38|
|第 20 章重启恢复|2121→2122|51.66→51.74|29.60→18.35|2860.13→647.48|34→18|873.16→807.66|
|第 41 章多系统|858→4243|11.18→55.75|155.61→19.87|6404.99→1897.54|50→32|886.02→1102.89|

四组均为 1080×1920、质量 5、目标 60。按真实时间采样，启动和进入主城窗口固定 7 秒和 10 秒，只用于覆盖操作，不能作为启动完成耗时。第 41 章在未进入业务时已存在后台调度差异，不能归因于改造。第 20 章重启后观察窗口出现 1327.57 ms 长帧。交易和第 41 章托管峰值有上升。尚未证明普遍提高 FPS 或消除长帧。

筛选六次和关闭页面窗口累计分配从 119299420 降至 4691208 B，装备下单等待成交窗口从 763059857 降至 59781554 B。两个窗口都包含背景系统。为读取报告、读取等级配置和核对最终装备，探针主动调用完整 Snapshot，对应 diagnostic-report、diagnostic-level 和 equipment-check。单独核算这些诊断开销。

## 构建

[任务顺序修订前的构建报告](../../outputs/sqlite-save/build-final.json) 与 [包内核验](../../outputs/sqlite-save/android-final.log) 来自相同版本 Unity 的隔离副本。运行时 670 份脚本、Editor 198 份脚本及 SQL 5 份源码在打包前与交付工程逐一匹配，未带入采样脚本。使用原项目 Oathx 构建设置，隔离公司名仅用于测试，未作为发布包交付。Android IL2CPP 构建 164.098 秒，0 错误、1 警告。该版实际 APK 374454251 B，SHA-256 为 0EAF5BB2432A9E6FCCDD4525AA3FE3602752217D6BB048B34D6FDE0F167A7927。独立核对 armeabi-v7a 和 arm64-v8a 均有 libil2cpp.so 和 liboathx_sqlite3.so，SQLite 摘要与来源清单匹配。

构建阶段可见 UIGrowthTrial.cs 的 CS0108，完整编辑器日志还出现 RecruitCallingView 的 CS0108 和 MiniwowBattleProjectileShaderSetup 的 CS0618。未见 SQL 编译错误。未安装或运行 Android 真机，未验证设备存储权限、IL2CPP 反射、实际 AOT 回调及断电持久性。



## 追加实测与修复

[分阶段 SQL 计数](../../outputs/sqlite-save/operations.csv) 是独立运行的累计计数差，未混入前述新旧版连续帧。queries 与 writes 记录框架查询和成功执行的写语句次数，包含同一时间后台业务。COMMIT 为窗口内累计耗时。serialize_calls 仅覆盖 MiniwowStore 直接调用 JsonConvert.SerializeObject，未计 JToken.FromObject 及外部系统 JSON。snapshots 为 HomeVillageEntity.Snapshot 调用数。开库在首次登录业务触发，包含新库迁移时的所有阶段，不含 Unity 冷启动。

- 个人副本首次建库 715.81 ms，第 41 章复测首次建库 1552.29 ms。已迁移的第 20、21 章重开分别为 9.04、7.24 ms。这些是单次 Editor 窗口数据。主城待机到商店关闭的常规场景均为 0 次全村快照、0 次 SQL 查询和写入。自动生产窗口 0 次快照、0 查询、61 条写入、32 次存档序列化，累计 COMMIT 135.18 ms。装备成交窗口 0 次快照、0 查询、4 条写入。第 41 章修复后探索升级与重试窗口 0 次全村快照、3 条写入。
- [第 21 章付费招募](../../outputs/sqlite-save/counter-Paid.log) 从原付费检查点已迁移的库重启，真实招募界面恢复 137。发出原结果确认事件后 pendingCall 归零，重复确认被拒，原来 28 条收据完全保留。过期招募池发生正常自动刷新。探针对确认前后各做一次诊断快照，最后一次在停止计数之后。
- [第 41 章修复前](../../outputs/sqlite-save/counter-Late.log) 领奖窗口曾产生 343 次写入。原因是 RestoreSnapshot 将当前章节排到内存字典最前，导致持久层错误地重排所有历史任务。现按已有 ordinal 投影，未变的任务沿用原收据，新增任务追加。存储端拒绝既有 ID 换位。[原场景再测](../../outputs/sqlite-save/counter-Ordered.log) 同一窗口为 6 次写入，提交累计 6.8872 降至 3.7758 ms。终库 336 条任务顺序和输入一致，状态、进度、生产基线与修复前终库逐行一致。重复领取仍只有一份收据。
- [顺序回归](../../outputs/sqlite-save/task-timing.csv) 在临时数据库上逆序装载相同任务记录，调用实际 Save，首次写入分别从 135、749 变为 0、0。后续 60 次保存的分配中位数从 13936、65584 B 降到 2176、7088 B。候选另测只追加一条，未作为真实游戏开任务的证据。
- [加载对照](../../outputs/sqlite-save/load-timing.csv) 使用原程序集和修订后的离线程序集。旧版从已加载的两个 JSON 字符串解析村庄和任务，新版每次重开已迁移的 SQLite、校验、读取两个模型、计时结束后关闭。第一轮独列，其后 20 次取分位数。个人副本 P50 从 7.9461 降到 1.6395 ms，3722808 降到 381600 B。第 113 章 P50 从 75.9806 降到 8.8645 ms，31593616 降到 2818776 B。此项不含开场影片、场景加载、业务配置恢复、首次迁移和操作系统冷缓存。旧版 open 栏的 0 表示没有数据库。
- [原始记录](../../outputs/sqlite-save/task-order) 包含修订后的测试及单独插桩帧。四组新旧帧对照为任务排序修订前的已实施版本，保留原样。后续顺序修订只针对任务保存，在原问题场景复验。此前整体数据不能当作修订后的二次全量跑分。


## 最终交付与独立验收

**已覆盖的机制通过，未发现尚未修复的阻断缺陷。** 独立验收代理只读复核源码、输入哈希、真实 SQLite 终库、故障日志、帧数据、微基准和最终 APK。实施者负责修改和单独操作 Unity。个人正式会话未进入测试。最终原生键复检时间为北京时间 17:53:46。

- [最终构建报告](../../outputs/sqlite-save/build-order.json) 和 [最终包内校验](../../outputs/sqlite-save/android-order.log) 对应任务持久顺序修复后的工程。构建耗时 80.3519 秒，0 错误、1 警告。隔离验证包在 D:/MWBuild-20261222/client/Android/1.1.0.1/install/1.1.0.1.1.1.apk，374392107 B，SHA-256 为 B80E3612C383AEAC8AE043936353FD596C3DEA01F66169C645D08B3A00F3F5FB。独立逐项检查 ZIP CRC、两种 ARM ABI 的 IL2CPP 和 SQLite 库通过，源码与交付工程匹配。保留上一轮 APK 为 D:/MWBuild-20261222/before-order.apk。
- [最终源码离线重编和回归](../../outputs/sqlite-save/delivery) 再次通过字段、锁、事务、唯一约束、重启、故障回滚和 [发布前后强杀](../../outputs/sqlite-save/delivery/interrupt.log)。重新生成的合同清单与前一版哈希一致。输出证据目录由本机保留，版本管理可能忽略 outputs。证据压缩包不含原始个人键、角色存档文件或数据库。
- 仍有性能边界。COMMIT 依赖磁盘，主线程遇锁可能等待 100 ms。大域内部按单域重写，第 41 章 explore 仍约 14 万字符，未按每个派遣字段拆行。高塔、狩猎等未结算上下文依然需要在活动域保存。开库校验和诊断完整导出会随总数据量增长，历史战报继续保留。新增字段仍要同步检查复制、差异、索引、升级和工具合同。
- 代表机制覆盖不能代替所有 UI、连续自然通关、所有旧工具端到端或真机测试。未覆盖物理掉电和付费号角待确认。第一章到第 113 章按合法历史检查点分段核验。现有数据不足以证明普遍提升 FPS、消除长帧或所有高频方法都达到 90% 降幅。
