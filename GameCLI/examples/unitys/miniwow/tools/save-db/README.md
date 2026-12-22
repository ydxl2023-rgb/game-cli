# Miniwow SQLite 检查点与性能复测

当前有效入口在本文。路径相对 miniwow，使用 pwsh 7 和 64 位 Python 3.11 或更高版本。只向全新目录恢复。不要把 DB、三键 JSON、注册表导出和个人账本提交到 Git。

## 工作方式

- development 的 XEntitySerialize.GetSerializeFilePath 使用 persistentDataPath 和类型哈希。Miniwow 同样采用本地持久目录，业务需要共享事务和独立战报，实际调用 MiniwowStore，不复用旧文件覆盖逻辑。Editor 的正式库在 persistentDataPath/Editor/miniwow.db，Player 在 persistentDataPath/miniwow.db。
- RPG3X 的 SqlDatabase.Migrate 按 user_version 顺序升级，ISqlSession.Query 返回物化行，Transaction 的回调同步。业务写入和旧档导入均由运行时执行。离线工具采用 Python sqlite3 的在线备份接口，检查完整性、外键、schema 版本、profile、村庄存在性和战报格式及 SHA-256。
- 正式库标志为 1，隔离库为 2。工具对源库显式 mode=ro 和 query_only，备份时固定同一读事务，即使源库处于 WAL 模式也只保存已提交状态。先将快照转换为独立的 DELETE 日志模式并关闭，再创建第二份镜像。恢复时要求外部记录的 SHA-256、两个不同文件、无副文件和全新目标目录。仅在恢复得到的测试副本中事务转换 1 到 2。不要把该文件放回正式路径。原样的正式备份单独保留。
- Editor 测试进程启动前指定 MINIWOW_SAVE_DIR 为绝对路径，使用无目录链接且位于正式目录外的私有测试目录。不要给已有的正式 Editor 会话注入测试参数。关闭测试进程后移除当前 shell 的环境变量。单操作者独占，换档前正常回到 Login，等待业务 Entity 释放。
- 保留项目双镜像要求。原生命名空间与 SQLite 分开核验，三键快照只表示业务检查点。正式档切换必须单独获授权。对离线源库使用 backup 备份，禁用普通文件复制代替在线备份。

## 命令

~~~powershell
$tool = 'tools/save-db/save_db.py'
$root = 'client/Library/SaveChecks'
python -B $tool check "$root/source/miniwow.db"
python -B $tool backup "$root/source/miniwow.db" "$root/a" "$root/b"
python -B $tool restore "$root/a/miniwow.db" "$root/b/miniwow.db" $recordedHash "$root/replay"
python -B $tool export "$root/replay/miniwow.db" "$root/rows.json"
python -B $tool stage "$root/verified-checkpoint.json" "$root/import" $checkpointHash
$env:MINIWOW_SAVE_DIR = (Resolve-Path "$root/replay").Path
python -B tools/save-db/test_save_db.py
python -X utf8 -B tools/save-db/inventory.py > "$root/inventory.csv"
~~~

$recordedHash 取自本轮双备份成功时另存的 sha256，$checkpointHash 取自已核对父链的合法检查点记录。stage 输入沿用原 CapturePreferences 返回的外层对象，村庄和任务是 JSON 字符串，开场是整数。输出同名 .json 与 .txt，选择该目录启动测试进程即可使用运行时迁移。export 包含所有表，包括不再由现有记录引用的历史战报，BLOB 采用 Base64。它不作为旧档迁移输入。空目录仅供独立新档试验。

## 工具迁移范围

- MiniwowChapterProbe.CapturePreferences 与 MiniwowPrebattleProbe.RestoreUser 继续提供原有三键接口。16 个 Editor 探针统一通过 MiniwowCheckpoint，读取 SQL 导出，写入按一次工具调用聚合到 MiniwowStore.Replace。缺失环境变量时拒绝。临时规则夹具与进度证据分开。MiniwowVillageProbe.ValidateRules 需要实际完成未领取 60102 的合法检查点，结束时同时还原任务和村庄。
- 连续主线、历史档、任务及装备交易使用 chapter-one-closeout/session.py、hospital-system 与 inn-system 的保护脚本、shop-market-system/acceptance/runner.py 的公共启停和恢复链。旧原生镜像只校验原生命名空间，单独比较停机前后 SQLite 三键和保护记录。连续主线的 MiniwowProgressProbe.ReadEconomy 使用当前 CaptureActivity，不再反射已经移除的 activitySettings。旧原字节比较遇到字段顺序或版本变化仍会拒绝，必须重新核对导入结果，不能跳过断言。
- performance 的 instrument.py 在临时源码副本插桩。VillagePerf 仅允许隔离库，SaveLedger 比较诊断快照与 SQLite。sample.ps1 保留退出后的库，verify_prefs.py 只校验旧键未变。summary.py 新增 P50、查询、写语句、COMMIT 合计和 section 序列化次数。section 只统计独立聚合写入，未覆盖其他 JSON 调用。旧 serial/read/bytes 等历史字段不再用于判断 SQLite 性能。
- [inventory-final.csv](../../outputs/save-db-20261222/inventory-final.csv) 按路径记录 C#、Python、PowerShell 和脚本引用、匹配次数及哈希。active-sqlite 和 editor-adapter 是接入点，probe-consumer 通过探针读写，native-protection 仅核对原生镜像。frozen、legacy-or-static 和 legacy-performance 包括冻结脚本、历史账本分析、快照副本及旧工具，不能直接作为当前进度验收入口。历史 review.py、原生注册表修复及直接调用 UnityEngine.PlayerPrefs 的旧驱动均禁止用于当前 SQL 验收。匹配分类不等于已跑通全部脚本，引用已接入的保护或探针也不能证明录屏、射线、业务链或验收结论。
- 运行前重建当前观察器和候选清单，旧冻结哈希继续用于对应历史版本。

## 微基准

~~~powershell
$work = 'client/Library/MW-DB-20261222'
./tools/save-db/bench.ps1 "$work/before" "$work/home.homeentity.village.json" "$work/measure-old"
./tools/save-db/bench.ps1 "$work/after" "$work/home.homeentity.village.json" "$work/measure-new"
python -B tools/save-db/compare.py "$work/measure-old/samples.csv" "$work/measure-old/inputs.json" "$work/measure-new/samples.csv" "$work/measure-new/inputs.json"
~~~

旧版程序集于实施前留存。新版由 tools/sqlite-save/compile.ps1 使用 MINIWOW_OFFLINE 与 UNITY_EDITOR 编译。Unity 随附 bin/mono.exe 为 x86，无法加载 Windows x64 SQLite。两版均由 mono64.py 加载 Unity EmbedRuntime 的 x64 SGen，独立进程预热 6 次、计时 60 次。计时前建立强类型委托，读取同一村庄文本，旧版直接注入反序列化状态，新版在全新隔离库首次导入后读取活动数据。只测村庄操作，不载入任务或开场，不包含配置、游戏帧或磁盘提交时间。完整诊断 Snapshot 包含战报还原。ActivityCandidate 已缩小为 Core 字段迁移用候选，不代表任意业务事务。

2026-12-22 的原始样本与输入哈希保留在 outputs/save-db-20261222，各轮分开。原始证据、工具测试、编译结果和业务验收分别判断。

## 2026-12-22 本轮实测

当前对照使用 [candidate/summary.csv](../../outputs/save-db-20261222/candidate/summary.csv)。同目录 before 和 after 下分别保留 inputs.json、mono.log、samples.csv。新版程序集 SHA-256 为 353A2D2C9CC772EAE8D478F694816D767127F5D362097D7EB46092071DFD851F，旧版为 4BAC4FC86E2CE26AD1DBC969A044EE72C5E9C0D1DFC86623F991404B519BD25C。两版村庄输入 SHA-256 均为 C366933DEF86DEFA0FC70967C9C28BF8BF7A04F138B315199D2A0124F9E97720。candidate 对应 isolated 改名后的重编译。外层的 before-x86 是最初的历史条件复核，旧版 Snapshot P50 为 17.7902 ms 和 5,307,016 B。目录 final 是改名前的中间构建，其余旧样本保留追溯，不能混入 candidate 的结果。

|方法|旧 P50 毫秒|新 P50 毫秒|旧分配中位 B|新分配中位 B|
|---|---:|---:|---:|---:|
|Count 连续一万次|0.0790|0.1360|0|0|
|诊断 Snapshot|16.0080|16.0413|8179264|4427408|
|CaptureActivity|0.8639|0.2478|386368|54832|
|CaptureEquipment|0.0136|0.0008|8888|2104|
|ActivityCandidate|0.8893|0.0010|386368|2344|
|诊断 Snapshot 两次|32.1500|35.0606|16358528|8854816|
|诊断 Snapshot 四次|64.0111|66.1880|32717056|17709632|

统计使用最近秩，60 个样本的 P99 等于最大值。新轮与其他编译收尾时间接近，机器负载未固定。完整诊断快照耗时没有改善，不应在高频路径调用。通用活动视图的分配下降约 85.8%，未达到 90%，缩小后的核心候选分配下降约 99.4%。这里不把 2 次或 4 次诊断调用当作实际布阵或升级路径。没有用该证据判定 UI、游戏帧、跨系统事务或 Android 通过。

同一村庄副本的 4 个战报、33 条任务领奖记录和其他表经双份备份、恢复到新目录、完整性检查后，全表导出 SHA-256 均为 d0bb3a9f8df1df1f2974916ebc1a466bb30bf67aef454786da7cd614e42509cb。见 candidate/backup.json、restore.json、ledger-hashes.json。该轮没有导入独立的任务键。另见 [五项离线工具测试](../../outputs/save-db-20261222/tool-tests.txt) 和 [引用清单](../../outputs/save-db-20261222/inventory.csv)。candidate/runtime.log 和 editor.log 是临时副本插桩与 Editor 源码的分离编译，各有两个旧警告，没有启动 Unity。活动脚本调用与真实 Play Mode 恢复仍需集成实测。

## 历史档数据层回归

[逐档结果与输入哈希](../../outputs/save-db-20261222/history.csv) 记录本机 Continuous 的真实历史检查点。每条来源的相对路径、交易标签、父哈希、输入哈希、程序集与校验程序哈希、日志摘要、表计数和源档复核结果见 [章节清单](../../outputs/save-db-20261222/chaptersA/manifest.jsonl) 和 [进行中状态清单](../../outputs/save-db-20261222/statesA/manifest.jsonl)。筛选按 transactions.jsonl 的章节和记录时间，核对同一日志相邻记录的 parent、输入 SHA-256 和任务文本中的 chapterId。未改历史进度，沿用各次原始来源及其辅助条件，未将这些检查点解释为单档自然通关。

- 原样 StoreChecks.compare 首次导入与独立进程重开均通过的章节有 1、10、40、112、113。第 113 章保留 748 条任务、744 条村庄领奖记录、20 条独立报告。第 1 章导出多出 10 个后来加入的顶层默认项。
- 第 27 章首次导入及库检查成功，原严格比较器在 manor 报错。保留 [失败原文](../../outputs/save-db-20261222/chaptersA/chapter-27-import.log)。对同一库独立重开，HistoryDefaults 递归比对每个原始属性、数组长度及顺序、值与类型，再将导出结果和当期类型读取原文后重新序列化的结果比较。新增 108 个庄园默认属性和 1 个 campaign 对象，全部原有值及默认项匹配，任务与开场匹配。见 [差异明细](../../outputs/save-db-20261222/chaptersA/chapter-27-defaults.log)。原严格比较器仍记失败。
- 首次导入及重开均通过的状态有第 41 章已付费集结（随机事件 Assembled 且有 attemptId）、第 15 章执行中派遣（Executing 且有 dispatchId）、第 20 章已付治疗（Healing 且 paidGold 大于零）、第 21 章待确认付费招募（pendingCall 非零，pendingCallReceipt 在 callReceipts 中）。以上状态重开时原字段逐值对应。未运行后续动作、再次扣款、动画或发奖，不据此判定业务生命周期通过。

复测使用 tools/sqlite-save/check.ps1 所编译的 check.exe。本轮路径为 client/Library/MW-DB-20261222/check-20261222-171244/check.exe。标签必须是全新的英数字串，输出保留在同名目录。严格失败时先看原始日志，检查库已存在后再执行 defaults，避免拿新库替代旧库。

~~~powershell
python -X utf8 -B tools/save-db/history.py $checkExe chaptersB
python -X utf8 -B tools/save-db/history.py $checkExe statesB --states
$out = 'outputs/save-db-20261222'
foreach ($run in 'chaptersB','statesB') {
    foreach ($row in (Get-Content "$out/$run/manifest.jsonl" | ConvertFrom-Json)) {
        ./tools/save-db/defaults.ps1 $run $row.case
    }
}
python -X utf8 -B tools/save-db/verify_history.py "$out/chaptersB" "$out/statesB"
~~~
本轮筛选读取 3460 条交易记录中的 2521 份不同 SHA-256 输入，未找到 pendingHorn 非零的付费号角待确认档。普通付费招募待确认已有实档覆盖，二者分开记账。
