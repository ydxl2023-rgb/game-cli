# 工具、复核与复现

全部命令从 examples/unitys/miniwow 执行。脚本刻意限定到本次 Windows 工作机，使用 pwsh.exe 7.6.9、Python 3.13、NumPy、pandas、psutil。分析工具没有在线依赖。原始运行保存在 C:/MWPerf22 和 D:/mwperf22，目录名区分批次。敏感检查点、注册表和堆转储只留在本机，不能作为测试附件上传。原始证据 [manifest.csv](manifest.csv) 按批次和文件名列字节及 SHA-256，目录见 [runs.csv](runs.csv)。[版本索引](versions.csv) 记录不同代次，不能仅凭相同的 Audit.exe 文件名区分构建。

## 仅复算

下列流程读取已完成的隔离输入，在工具目录重建派生文件。复核时先复制工具至新目录保留原结果。不要运行 next.ps1 重放全部 GUI 测试。若旧盘目录已移除，使用现成聚合表和独立复核记录，勿自动恢复个人档。

~~~pwsh
$a = (Resolve-Path tools/performance/audit22/core).Path
$env:PYTHONPATH = "D:/mwperf22/py;$a"
python -B -X utf8 "$a/details.py" soak113 pages113 trial14 battles41 deal history41
python -B -X utf8 "$a/details.py" early mid test41 advanced/previous advanced income113 dispatch15 event41 opening editorPlay
python -B -X utf8 "$a/storage.py" soak113 pages113 trial14 battles41 deal history41 early mid test41 advanced income113 dispatch15 event41
python -B -X utf8 "$a/editor_table.py"
python -B -X utf8 "$a/compare.py"
python -B -X utf8 "$a/score.py"
python -B -X utf8 "$a/refs.py"
python -B -X utf8 "$a/hot.py" t113
python -B -X utf8 "$a/rank.py"
python -B -X utf8 "$a/summary_all.py"
python -B -X utf8 "$a/web.py"
~~~

早期历史轮次以各自 steps.tsv 和 notes.tsv 为准。普通场景用 report.py，D 盘负例直接调用 report.analyze(Path('D:/mwperf22/D113')) 等。hot.py 大表复算需要数 GB 可用内存。rank.py 的人工评语绑定本次方法 ID，换包后必须核对 map.tsv 和源码行。framework/review.py 为独立读数路径。其他微基准、UI 清单与堆解析的命令见各自目录。只读 SQL 后验统计 storage.json 中 heroes 统计金币账本键，growth 统计成长键，英雄人数以 recruit.heroes 为准。

## 新一轮运行的保护和顺序

1. 先读三层 AGENTS.md、存档规范、项目和 Oathx 技能。记录提交与未提交文件，核对被测资产、LocalPackages、配置、Packages 与 ProjectSettings。以两个独立的新空目录替换脚本中所有 C:/MWPerf22 与 D:/mwperf22 常量，包含 C# 守卫和 Python 盘符。不能覆盖本次证据。按 safety.py 只读导出正式 Editor 命名空间，对照原生双备份、预期哈希、Player 键、SQLite 与副文件。该脚本按本次正式库不存在的状态核验。若状态已变，先按最新存档规范备份核验，不能导入旧注册表。
2. 在新盘物理复制 client 的工程输入，排除链接、用户存档、锁和临时文件。检查依赖解析和编译缓存。只在副本更换 companyName 为独立值。正式 MiniwowStore 的 sandbox 原本仅 Editor 生效，build.ps1 只在隔离副本扩展 Windows 路径并在无 sandbox 时中止。先核对实际源码替换成功、独立公司、无正式目录回退及隔离标记，才能构建和运行。产品规则、奖励、游戏时间和配置保持原样。不得与其他 Unity 操作者并行。
3. build.ps1 默认仅 release。等待返回 PID 退出，核查构建报告、Windows x64 Mono、Bundle 索引、场景与 boot.config。AuditBuild 参照 Android 工具的按目录标签和 BundleBuilderEditorUtility，换用 Windows target。旧索引缺页，不能直接借用 Android 产物。Player 使用 Bundle，Editor 用原配置。首轮两个包均产出并实际运行，但 finally 恢复配置时旧引用失效，已从源工程恢复副本配置，工具已改为重取对象。该修订没有重新全量构建验证。
4. 目前禁止启动带 PlayerConnection 的构建。常规帧用无连接普通包。需要分配量时，在隔离根新建 trace/Audit_Data/Managed 空目录供 native.ps1 输出本地计数 DLL，无需启动开发包。按 Bee 实际 rsp 路径核对 diagnostic.ps1 的 business 模式，用发行版编译参数及 AUDIT_ALLOC 定义，仅替换隔离业务程序集。原生工具依赖 VS2022 x64 BuildTools 和 Windows SDK。extra 是同一构建按 rebuild.ps1、extra.ps1 加入更多观测命令后的版本。历史 trace 由 Rewrite.cs 按 Roslyn 方法体加 AuditScope，独立解析旧 calls.bin 即可。运行前验证 [源码差异](delta.json) 和每次分配哨兵。
5. plans.py 生成动作表。run.py 的输入顺序为新批次名、模式、合法检查点名、方案名，例如 fresh113,business,chapter-113,quick。save_db.py stage 比对源 SHA 后创建新目录，独立进程通过环境变量传路径，退出后 check 校验。restart 仅限本轮已验证的隔离库，同目录 previous 封存第一次。blank 是新建空目录。Editor 仅对隔离副本执行 AuditBuild.Play。玩家窗口须可渲染，尽量放后台且不抢焦点。结束复核退出、异常、实际登录、受理、账本、状态转移和文件完整性，再核验正式档与原有 Editor。

## 数据字典

- frames.bin 小端 272 B，列序和单位见 report.py。LateUpdate 在本次命令执行前写当前记录，下一段墙钟包含命令。首条自 Awake 起算。Recorder 的 LastValue 通常落后一个完成帧，查尖峰时另看下一条。frame 断号、错误、焦点、分辨率见 runs.csv。命令标签只指时间区间，不能用于因果归因。
- steps.csv 每步帧数、总秒、FPS、线性插值分位与严格大于阈值的计数。ms 是墙钟，main 等 marker 从 ns 转 ms，含等待。alloc 与 threadDelta 为平均 B/帧，mono、heap、used、reserved 是末值 MiB，Peak 为窗口最大。空值、原始 -1 或无有效信号的常零计数不作零耗时解释。spikes.csv 按最高阈值互斥分类，slow.csv 保留全列。系统表原始 B 转 MiB，diskRead/Write 为整机累计，foreground 为系统前台 PID，不能用来替代 Game View 选择状态。
- calls.bin 头为时钟频率，随后方法、父方法 ID 及总/自身 ticks、总/自身 B，负号标记帧。汇总只含选中的同步 C# 方法，跳过构造器、表达式体、迭代、异步、生成配置和第三方。Self 扣已插桩子调用，保留库、等待与探针成本。总量比例的分母按榜内相应列求和，Total 存在嵌套。调用边在 parents.csv，主调用者之外的路径也要检查。全程和待机两套 CPU/GC 不能合并。主线程回调按新建对象大小计量，独立于 Recorder。SQLite 离线使用另一运行时。
- actions.csv 记录命令、开关状态和清点，notes.tsv 为最终依据。objectsNCounts.csv 含资源模板和隐藏对象，Types 与 Top50 仅含探针选择的非组件资源。缓存数、活跃事件、登记 ID 各自独立。页面 cycles.csv 含首开和清点，panels.csv 的热轮去掉首轮，以每次开始至检查前的最高帧耗做分位。并发主城活动也计入。原始输入不对外分发。
