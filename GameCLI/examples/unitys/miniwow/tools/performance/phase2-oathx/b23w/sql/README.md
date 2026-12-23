# B2 隔离写入实验

[实测结果、业务核验和回退建议](RESULTS.md)

**采用建议为保留正式同步提交。** 这份原型只在独立数据库验证已经确定的写入及回执。不能据此承诺将真实 UI 扣费、发奖和通知全部移至提交后仍可保持原时序。异步回执含轮询延迟。原有 SQLite COMMIT 慢帧只定位到调用墙钟，底层原因仍可能与磁盘、锁或线程调度相关。

## 来源与差异

- 参考源码扫描 560 项，205 项漂移，清单见上层 raw/drift.json。未刷新学习基线。已核 development 的 XEntitySerialize.GetSerializeFilePath 采用 persistentDataPath 和哈希名。它没有 Miniwow 的多表原子提交模型，development/client/LocalPackages 无 SQL 包。本批不新增依赖。
- 目标包 com.oathx.sql 0.2.0 的 README 记录取自 rpg3x c405717409e686fe9130763c5a29928d978322bb 的独立快照。Windows sqlite3.dll 与 native-provenance.json 一致，SQLite 3.54.1，公有领域。文件散列见 [fault.json](fault.json)。维护时应先核 RPG3X 对应源码再增量迁移。正式包不变，S3 在独立目录编译一份诊断副本。另核当前 rpg3x 的同名包仍为 0.1.0，Miniwow 的 0.2.0 已采用静态线程局部授权标记、查询与写入计数、COMMIT ticks 和列名序号共享，不能直接替换为 rpg3x 版本。
- rpg3x 的 LocalServer.Enqueue、Run、Reply 由单一所有者消费并向调用线程投递结果。AUDIT22 已复用同步 Transaction 验证合成命令。这里仍用单一线程和同步回调，增加已接收但未交付结果总量上限、失败阻断和同一业务序列的主线程轮询。不安装本地服务器、RPC 或新调度包。
- HomeVillageEntity.Candidate 按写域隔离可变分区。Commit 先校准成长、生命和钱包，再调用 MiniwowStore.SaveVillage。Freeze 将战报存为不可变内容并回填本库 ID。WriteFields 写标量、差异账本和聚合 JSON。领奖收据与 task 已完成到已领取的条件更新同事务。SaveTasks 同步写入任务差异。SqlDatabase.Transaction(Action) 经泛型重载持锁，BEGIN IMMEDIATE，回调，COMMIT，异常时仍处于事务则回滚。Commit 返回后才替换 state，任务路径更新 committedTasks。SaveOpening 是独立 Execute，选用开场已完成的档。若运行时存在未捕获的写入，全表摘要不一致会使实验失败。

## Player 测量

从 miniwow 根目录用 PowerShell 7。只由串行 Player 操作者执行。先完成上层 A1 和真实保护检查。只在新的输出路径编译和运行，禁止覆盖旧结果。

~~~powershell
$env:PYTHONPATH = 'D:/mwperf22/py'
$dir = 'tools/performance/phase2-oathx/b23w/sql'
python -B "$dir/build.py"
python -B "$dir/build3.py"
python -B "$dir/player.py" sqltask+2
python -B "$dir/player.py" sqlclaim sqltrade sqlinn sqlheal sqldispatch
python -B "$dir/player.py" sqlfault
python -B "$dir/player.py" sqltrade+2
python -B "$dir/player.py" sqlinn+2
$cases = 'sqltask2 sqlclaim sqltrade sqlinn sqlmeal sqlheal sqldispatch sqltrade2 sqlinn2 sqlmeal2'.Split(' ')
python -B "$dir/analyze.py" @cases
python -B "$dir/compare.py" metrics-sqltask2-10.csv
python -B "$dir/accounts.py" @cases sqlfault
python -B "$dir/index.py"
python -B "$dir/eligibility.py"
~~~

首构建使用上层 A1 发行包、克隆工程的 Roslyn 响应参数和第一阶段同一主线程 Mono 分配计数器。历史构建、运行目录和清单不得覆盖。复现实验需在新目录按同一流程生成新清单。

- S1 的 sqltask 在全表检查被 SqlDatabase 的只读语句保护拦截，保留失败目录，不计入样本。S2 采用包测试使用的 SELECT journal_mode FROM pragma_journal_mode，未降低保护。见 [S1](build-hashes.csv) 与 [S2](build-hashes.csv)，S1 旧脚本见上层 raw/sql1。保留 S2 的 player2.py、build.py、SqlCapture.cs 和 Replay.cs。
- 依据 [独立复核意见](../review-sql.md)，[build3.py](build3.py) 校验 S2 清单并复制到全新 S3，单独编译 Oathx.Sql 与 Assembly-CSharp。S3 保留 S2 原生库、事务、原始冻结指令、摘要及故障复验代码。新增 [逐笔账本](S3/Ledger.cs)、[重放](S3/Playback.cs)、[逐帧采样](S3/Environment.cs)。[S3 清单](build-hashes.csv) 包含生成副本和实际程序集。没有将 SQL 包或探针写回 Miniwow 或 development。
- player.py 复用上层 run.py 的个人镜像检查、隔离公司、偏好与选库保护。重跑可加 +3 生成新目录。原始证据位于 C:/MWB23w/对应标签。未指定 sqlmeal 时会在 sqlinn 后自动执行 sqlmeal。当前 Continuous 缺聚合 transactions.jsonl，sqlclaim、sqlfault 改以 Closure03 记录 174、186 验证第 13 档及相邻两档，任务 60974、60979 均已完成。sqlmeal 以 MW055-R4 记录 068、092 验证第 9 档与相邻两档，139 号英雄已有 22 金币付款且正在用餐。两者均通过 history.read 校验 SHA-256 及章节。其余使用上层相同合法输入，不从跑过的数据库起步。业务或重放失败原样保留，完成保护检查并确认进程退出后才继续下一项，汇总失败标签。

### 采样与配对

1. 在原本同步的 Player 中触发业务。升级沿用第一阶段按钮与射线检查。SqlCapture 在 SaveVillage 和 SaveTasks 的回调中记录原 SQL、复制字节参数并冻结指令。核对每条受影响行数和战报回查，遇到未知查询立即停止。original.csv 每笔关联编号、原始帧、调用栈、托管线程和计时。candidate 是返回该候选的构造时间，未关联时为零或负数。json 仅计 section、任务集合与战报的 JSON.NET 编码。freeze 是生成重放指令、逻辑负载统计及账本增量的开销。pub 为实体 state 替换或 committedTasks 更新。restored 为后续设施、英雄恢复完成或任务基线提交后的标记。不代表实际 UI 已绘制，任务对象也可能已先改变内存状态。
2. statements.tsv 只在原始事务所在线程逐条记录。以 id 和 ordinal 关联 BEGIN、执行语句、回查及 COMMIT。prepare 含 SQL 检查、编码、原生编译及参数个数校验，bind 为实际 Bind 循环，setup 含缓冲释放与列检查，step 含 SQLite Step、结果校验及查询结果物化。普通语句总墙钟 sql 还含锁、Finalize 及诊断开销。调用者进入 Execute 之前的对象数组构造未独立计时。记录参数个数，逻辑 bytes 按 UTF-8、原始 BLOB、数值 8 字节估算，不能折算为物理写入量。该阶段含调用栈、计时、冻结开销，不能当作正式包速度。
3. sqlReplay 固定已成功提交的指令前缀和全表摘要。真实游戏继续同步运行。每轮由同一输入新建文件，走 Create、Upgrade、Import，校验独立标识 2、schema 2、DELETE、FULL、完整性及外键。计时前重开读取诊断账本并预留 30 帧，采样器另预热一帧。每组按 SA、AS、SA、AS、SA 固定配对，S 是主线程同步，A 是单工作线程。同场景 5 对共用同一 Player 的热资源，不能当作 5 次独立冷启动。除执行线程外，逐笔操作及参数一致。
4. 每帧至多提交一笔，前一笔未确认时后继不提交。异步调用方在 LateUpdate 轮询。真实深度在 TrySubmit 后读取，包含待消费回执。收到成功回执且序号连续后，主线程才将冻结变动应用到隔离账本。每轮重开后核对所有 ledger 表、任务进度与领取状态、所有 section 原文、战报指针及主要村庄标量，再以 rowid 排序对所有表的列类型、值、BLOB 和行数计算 SHA-256，与原始前缀比较。真实游戏实体和 UI 未改为异步，不将退出时继续变化的游戏库当作冻结前缀。
5. sql.csv 为 Stopwatch ticks，频率见 rounds.csv。main 是提交调用墙钟，同步含提交、异步仅入队。wait 为提交到工作开始，begin 为进入事务到回调入口，write 为回调，commit 为底层计时，durable 为提交到事务返回，notify 为返回到消费，apply 为主线程账本应用，pub 为提交到隔离账本生效。墙钟不能等同 CPU 阻塞时间。tps 按首笔提交到末笔发布计算，合并 writesPerSecond 按完整帧窗口计算，均受帧节拍约束。exit 是所有回执完成后的关闭与 join，积压排空另测。processWrites 是进程 I/O 写传输计数差，含其他写入。系统级物理盘采样见 system.csv，无法分离 SQLite 介质写入。
6. frames.bin 取 start 之后至 end 的帧间隔，含首笔提交到末笔发布的后继间隔。foreground.csv 排除一帧预热后须覆盖 start 至 end 每个边界，含末笔回执。核实 Unity focus、Win32 前台 PID、窗口可见非最小化、1080×1920、每帧实际 draw、renderedFrameCount、页面栈与缓存对象、资源 ID 和引用、Bundle 状态。state.tsv 保留每轮页面和资源清单。页面、缓存、Bundle 签名仅用于进程内相等比较。在途 Widget 打开、UI 资源请求、正在加载的 Bundle 总数须为零。相邻两轮各自稳定且各项状态相同时才配对。未配对原因保留在 excluded 列。matched 是现场条件判定，included 再排除与历史档扫描同期的 sqlinn、sqlmeal，重跑使用全新目录。少于三对的场景需补测。分位、GC 和内存按上层 report.py 口径，内存变化为窗口端点差。
7. [accounts.py](accounts.py) 对各轮逐表独立计算摘要，使用 save_db.reader 只读核验完整性、外键和战报 SHA-256。通过 [reconcile.py](reconcile.py) 从原始三键和 ledger.tsv 逐笔重建库存、余额、建筑、生命、任务进度及状态并与重开数据库核对。按新收据识别领取、治疗、用餐和派遣结算，检查成交、装备归属、等级和扣款。检查未命中时记录 false，不能凭操作名宣称已覆盖。原始 ledger.tsv 仅保存在本地隔离目录。报告内用截短摘要代替服务与派遣标识。

## 故障与恢复

~~~powershell
$art = Join-Path $env:TEMP ('sql-b23w-' + [guid]::NewGuid())
dotnet run -c Release --project "$dir/S3/check/Check.csproj" --artifacts-path $art
dotnet run -c Release --project "$dir/FaultChecks.csproj" --artifacts-path "$art"
dotnet run -c Release --project 'client/LocalPackages/com.oathx.sql/Tests~/Acceptance.csproj' --artifacts-path "$art"
~~~

[S3 离线自检](S3/check/result.json) 使用诊断版 SqlDatabase 源码与实际 Ledger.cs，记录 10 条语句，核实两种线程模式下回执发布前原值不变、发布后 8 项变更、重开 13 个键一致。

.NET 10 隔离原生 SQLite 同一 WriteLane，全部测试仅用新建临时合成库，和合法业务实验分离。原包 44 项断言通过。见 [本批摘要与哈希](fault.json)，原始 fault2.log、acceptance.log 本地忽略。容量 8 包含在途和待消费回执。暂停消费期间重复序号和第 9 笔被拒，恢复后顺序排空并核余额 92、收据 8。100 ms 锁冲突、重复键、无效写、无法创建回滚日志均未持久化部分扣费。前驱失败时已接受的后继取消。模拟回调失败后重读余额和收据。事务中断进程重启为余额 100、收据 0，提交后交付前中断为 99、1。重试同一收据两条路径最终均为 99、1。工作线程调用 Environment.Exit 仅限受控测试子进程。此证据不覆盖物理断电、Player 系统挂起或真实故障下 UI 恢复。

另设 sqlfault 专用 Player 进程，以 sqlclaim 相同合法输入产生新的已确认指令序列。只对 failure.db 重放副本注入约束错误。先确认已提交前缀，再让正常领奖事务写完并在提交前制造主键冲突。重开须与之前完全相同。重试成功后模拟丢失发布回执，重开后跳过已经提交的一笔，继续余下事务。最后全表必须与捕获终点一致。不会将故障库当作新业务测试初始档。独立校验工具 accounts.py 还递归核对 section 内 reportId、战报摘要、领取收据与任务对应、全表行序及值、检查点散列、材料和业务结果变化。故障脚本知道丢失的准确事务位置，正式接入仍需可靠的跨进程身份核对。

## 采用前提和回退

正式接入需将现有同步调用者改为等待已提交结果的明确业务流程。权威请求标识、同一账本依赖串行、失败拒绝和 UI 等待都要在扣款、奖励、派遣及结算逐条验证。已提交却未展示时应按持久收据重建，不能重发交易。当前命令序号只在单次重放有效，不能替代跨进程业务幂等键。真实发布会导致递归事件、任务观察和其他提交，不能把捕获的 SQL 当作已完成的生产异步迁移。原型无在线超时接管，worker 永久阻塞时退出 join 仍可能阻塞。保持正式同步链，无需动数据库、偏好、事务或存档版本。停止调用 S3 并改用正常 Player 即可退出试验。隔离文件只作取证。
