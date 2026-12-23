# Miniwow 主城长帧追踪

> 仓库保留报告、复验工具和汇总数据。文中的部分证据链接指向采集机保留的原始明细或机器快照，范围见[本目录忽略规则](.gitignore)。

工具位于 tools/performance/longframe22，复用相邻 audit22/core 中已通过真实运行的隔离路径、检查点、动作探针、帧格式和分配回调。只用于本机 Windows x64 Mono 的非开发包，禁止复制到正式 client 运行。工作目录为 examples/unitys/miniwow。保留独立公司、原始注册表双备份、独立路径和输入指纹核验。每次使用新标签且单个 Player 串行运行。

## 范围与实现

- development 与 Miniwow 的 GamePlugin.Update 都驱动 Entity 更新。development 有 RPC，Miniwow 先调用基类再检查 running。沿用 XApp.Update 的 XRes 与 XPluginManager 顺序和现有 XPluginUtility.FireEvent/PostEvent 入口。SqlDatabase.Transaction 内 ExecuteInternal 的实际 BEGIN IMMEDIATE、COMMIT、ROLLBACK 分支分别计时，不改变提交策略。仅做计时，不拦截业务结果。参考索引复查 stale，D:/mwperf22/drift-long.json，未刷新旧基线。
- build.py 使用隔离工程 Bee 的发行版 rsp 和原 Roslyn 重写器。生成副本在 D:/mwperf22/lfcode，独立运行目录 D:/mwperf22/lf22。map.tsv 记录方法 ID、行号、类型。LongTrace 为同步主线程计时，记录直接父序号、QPC 起点、Inclusive ticks 和当前线程分配量。异步完成、协程、未插桩方法和引擎原生阶段不保证有栈。事件只记类型，SQL 不记录正文或绑定值。Windows 记录 GetThreadTimes、周期数和前台 PID。线程状态为约 40 ms 加采集耗时的离散观察，磁盘约 100 ms 一次，无法替代 ETW 连续调度记录。进程写入含探针写入，盘读写含其它进程。
- 按相邻 LateUpdate 墙钟差严格大于 50 ms 触发，环形缓存 65536 项。spans.bin 包含异常前后各最多 60 帧的调用事件，重叠窗口共用，首尾和容量受限。important.bin 独立保留事务边界、校准和大于 10 ms 的选中调用。选中事务命令离开时记录，不代表一定提交成功。序号与父序号可追溯对应业务。第一帧不计长帧。GC.CollectionCount(0)、主线程 B 与下一条 GC.Collect、Main Thread、WaitForTargetFPS 标记单列，后者可能跨帧。进程退出前先关闭采样，正常退出后再查隔离库和正式哈希。游戏进程被强行终止会丢失未刷出的缓冲。
- record.py 使用 save_db.py stage 比对合法 chapter-113 源哈希。校准只在固定步骤 sleep 85 ms，随后 10 个 30 秒窗口交错开关插桩。两组保留基础帧记录和 Mono 分配回调，因此测的是新增范围计时的边际开销，不能证明全套工具没有影响。验证要求同一异常命中已知方法、时钟连续、全部开关边界正确、真实绘制、提交可见、线程 ID 匹配，开启后帧率大于 50、P95 增幅低于 3 ms、CPU 增幅低于 0.5 ms/帧、分配中位差小于 1 KiB。这些为本次工具自检门槛。验收后锁定采样 DLL 哈希。
- 正式 30 分钟使用原主城交替协议。先验证登录与弹窗，每分钟 28 秒计数后静置、6 秒方向输入、26 秒停止。最后额外清点和正常退出。没有人工停顿、清缓存、强制 GC 或强制卸载。保持 1080×1920 实际渲染、非激活窗口，可能在桌面后方可见。完全隐藏时历史有无绘制的负例。

## 使用和证据

~~~pwsh
$b='tools/performance/longframe22'
$env:PYTHONPATH="D:/mwperf22/py;"+(Resolve-Path 'tools/performance/audit22/core')
python -B "$b/build.py"
python -B "$b/record.py" newCheck verify
python -B "$b/record.py" newTown town
~~~

在 pwsh 7 运行。构建只适用于现有隔离副本，需先核对版本、sandbox 差异、无 PlayerConnection 和当前正式存档保护状态。record.py 退出会自动调用 analyze.py。若需复算已退出样本，可单独执行 python -B "$b/analyze.py" newTown。原始文件在 C:/MWPerf22/标签。审核时先看标签目录下的 verified.json 和工具目录中的 before/after，然后查看工具下对应标签的 result.json、steps.csv、long.csv、context.csv 与 transactions-and-slow.csv。缺少任何完成信号时不要签收。

long.csv 的 path 是已测方法中扣除直接已测子项后耗时最大的路径。主城范围应按 main 统计，长帧列表还含启动和登录。rootMs 代表已覆盖的最外层墙钟，若明显短于整帧，不能把整帧归给表中最大项。比较 calls 与 captured，缺失的事件不得用来证明没有业务调用。线程 CPU 的时间片粒度较粗，单帧为 0 时还应查周期数和相邻帧。COMMIT 与操作系统写入重叠只说明相关性。

## 2026-12-22 校验记录

- [lfcheck1](lfcheck1/result.json) 在第 1219 帧捕获独立 85.80 ms 人工等待。5 分钟对照开/关分别 8956/9000 帧，P95 为 19.61/19.31 ms，P99 为 25.90/20.92 ms。9 个自然长帧都在开启组，最差 82.70 ms，全部未叠加 COMMIT。首轮的线程状态采样器在校验开始后手动补启，因此最早时段没有离散线程样本。各轮都在主线程内直接记录 OS CPU 和周期计数。不能仅凭这轮认定探针无干扰。
- [lfcross1](lfcross1/result.json) 按 12 个十秒窗口交叉复测，独立等待 84.93 ms 命中。开/关 P95 为 19.349/19.346 ms，P99 为 20.338/20.174 ms，平均线程 CPU 3.183/3.171 ms，每帧分配中位均为 143468 B。两组无自然 >50 ms 帧。首轮偏差未重复出现。验证的是采集、对时和分段归因能力，无法据此排除极少数工具干扰。任务管理器可见诊断进程，系统线程采样器自身有 CPU 成本，每个样本耗时见 costTicks。此轮起由 record.py 一并启动。
- 系统 QPC 与 Unity Mono 的 Stopwatch 起点不同。分析程序按同一个主线程的累计 CPU 计数做固定偏移对齐，将离散样本匹配到相邻帧的计数区间。按五段交叉验证，偏移估计极差首轮 1 ms、复测 3 ms。各轮 alignment.json 留存估计，偏差过大中止自动归因。关联到长帧的线程状态仍是离散信号。
- 正式样本 lftown30 由 Python 进程 53808 运行，Player 48256，2026-12-22 19:57:50 北京时间启动。启动不等于验收，运行状态按 C:/MWPerf22/lftown30/notes.tsv、thread.csv 和 os.csv 查看。完成后看 lftown30/result.json、long.csv、lftown30after.json 以及 D:/mwperf22/lftown30.err。
