# 第 113 章主城内存快照

**Development Player 主城中，已识别的托管对象浅大小为 70,950,004 B。配置可达 38,758,420 B，Spine 骨骼数据可达 18,574,904 B。UI、运行时和骨骼大量共享对象。** 单点 GC 已用计数 379,637,760 B，无法据此把整个差额分配给业务系统或判定为泄漏。另一次诊断中强制收集后该计数降到 110,010,368 B，保留堆未缩小。

## 采集与计量范围

Windows x64 Mono，Unity 2022.3.61f1，隔离测试目录 C:/MWPerf22。两轮输入均为 chapter-113，来源 SHA256 为 7ca1b0071c681e95d7a79cfb157aabdeecdb8f8a103ca5706cc3f7e4698cdf55。每份 summary.json 另附原始 .snap 哈希与元数据，格式号 16、捕获标志 3。原始堆可能含敏感信息，仅在本机处理。交付仅有聚合类型、字段名、引用边计数、计量和摘要。未导出字段值、内存地址或字符串内容。

|文件与结果|可达对象|浅大小 B|GC 已用 B|GC 保留 B|已用减浅大小 B|原生对象数 / B|
|---|---:|---:|---:|---:|---:|---:|
|snap113/10.snap [主城](development113/summary.json)|918146|70950004|379637760|394194944|308687756|15798 / 541349984|
|GC113/10.snap [干预前](gc10/summary.json)|909791|70715730|353185792|395505664|282470062|15798 / 541455797|
|GC113/12.snap [干预后](gc12/summary.json)|909791|70715730|110010368|395505664|39294638|15798 / 541455797|

player113 为同一 snap113/10.snap 早期输出，未含完整来源分析，以 development113 为准。三份 GC 堆区段长度均与保留值吻合。主城解析 GCHandle 16310/16310，静态引用 1134，实例引用 1172358，邻接对象未见区间重叠。主城的 15798 个原生对象也与相邻清点一致。原生对象表最大的 Texture2D 563 个共 241947390 B，RenderTexture 9 个共 198722808 B，TextAsset 280 个共 61009985 B。这里使用快照自身的对象大小，不能将其再与 GraphicsUsedMemory、进程工作集或 Profiler 总量相加。

**干预量应从相邻帧读出。** GC113 两张快照间隔约 7.04 秒，其间已有自然收集。frames.bin 第 1594→1595 帧，收集计数 117→119，已用 382009344→110010368 B，下降 271998976 B（259.40 MiB），保留均为 395505664 B，后帧墙钟 39.795 ms。第 1204 和 1596 帧分别约 506.92、453.27 ms，包含快照干扰。两张图恢复出的总对象数、总浅大小相同，不保证实例身份或所有内容相同。该干预支持“存在大量可回收分配”，不能据此建议线上强制 GC，也不能排除长期增长。干预后仍有约 37.47 MiB 未被名义浅大小解释，需结合 VM、保守扫描、其他根、布局和时序排查，不能直接称为碎片量。

## 哪些系统能到达这些对象

下表取 [主城来源](development113/reachability.csv) 的可达闭包。每行内部按对象地址去重，跨行有重叠。静态字段、全部指定类型实例均可作遍历起点，后者未必是 GC 根。

|起点|起点数|可达数|浅大小 B|复查线索|
|---|---:|---:|---:|---|
|Config.Excel|143|514144|38758420|manorAuraConfig 7235500、towerHeroConfig 5255476、fightWaveConfig 4220916 B|
|Oathx.Widget.UISystem|1|290059|23660942|widget.extension/Runtime/Scripts/UISystem.cs 第 73、84 行，当前及缓存关系|
|HomeRuntime|1|268095|21392060|与 UI、Spine、RuntimeManager 共享|
|Spine.SkeletonData|67|241911|18574904|System.Single[] 79853 个 9339336 B。Animation.cs 第 194、288、558 行的曲线和帧数组|
|Newtonsoft 静态字段|97|46121|3234547|序列化相关缓存仍可达|
|XRes 静态字段|2|32151|2861832|8349 个 AssetInfo，com.oathx.bundle/Runtime/XRes.cs 第 66、88 行|
|Oathx.Entity.XEntityManager|1|14706|997228|包括当前村庄、任务等，不能直接视为 Entity 本体|
|HomeVillageSave|1|5848|469336|HomeEntity.cs 第 116、228 行，经 village、state 持有|
|TaskCollectionEntity|1|8299|491452|与其他来源可能共享任务数据|
|FightReport|6|1373|83596|本场景可达部分，未加载的数据库历史不计入|
|MiniwowStore 静态字段|8|770|61500|含 TaskReceipt 748 个 47872 B，MiniwowStore.cs 第 23 行与 .Ledger.cs 第 11 行|
|Oathx.Sql.SqlDatabase|1|4|248|仅托管图，不含 SQLite 原生内存|
|Oathx.Widget.UIDefaultCacher|1|62|4774|widget/Runtime/ResourceManager/UILoader.cs 第 148 行，仅此缓存路径|

- [类型明细](development113/reachable_top.csv) 中配置包含 154515 个 Int32[] 共 15785588 B、206275 个 List&lt;Int32&gt; 共 8251000 B、47830 个字符串共 3170060 B。同源 [离线配置重建](../README.md) 测得 514122 个、38757892 B，图规模相差 22 个、528 B。优先核查大型表中空列表、数组实际容量和关卡访问分布，再比较分段加载的启动、首次进入与常驻成本。
- [来源交集](development113/root_sets.csv) 中，Spine.SkeletonData、AuditProbe、UISystem、HomeRuntime、RuntimeManager 五者共享 240346 个对象共 18436596 B。分别将 UI 和骨骼列作独占预算会严重重复。应在同一资源生命周期中对照开关界面、退回登录和再次进入后的 SkeletonData、纹理、材质数量与引用路径。采集器自身通过 runtime 引用 HomeRuntime，只有 AuditProbe 这一指定起点能到达的部分为 53 个、278453 B。测试退出后滞留时须额外排除探针强引用。
- 这些数字不能从非正式构建外推到 Android IL2CPP、完整 Editor 或所有角色/战斗场景。配置为最大已识别来源，仍须结合每秒分配、长帧和真实访问频率决定优先级。

## 离线复现与限制

在此目录用 PowerShell 7、.NET SDK 10 和 Python 3。目标应使用新目录。构建缓存放在用户临时目录，工具不启动 Unity、也不碰存档。

~~~powershell
./ReadSnap.ps1 -Snapshot C:/MWPerf22/snap113/10.snap -Destination "$env:TEMP/MiniwowSnapRepeat113"
python -B test_container.py "$env:TEMP/MiniwowSnapSurvey/bin/SnapSurvey/release/SnapSurvey.dll"
python -B compare.py
~~~

- [Snapshot.cs](Snapshot.cs) 读取分块目录及定长、变长列，[Heap.cs](Heap.cs) 与 [Program.cs](Program.cs) 解析元数据、恢复引用并按类型汇总。格式依据本机 Editor/Data/Resources/PackageManager/Editor/com.unity.memoryprofiler-1.1.6.tgz，SHA256 为 37A193DEDFBAB6606F15AFC436816FE539749BF186C08DCDCE8986BED7F3A44F。核对包中 Editor/MemorySnapshot 下 Reader/QueriedSnapshot 的 FileReader、Entry、EntryType，FormatDataTypes 第 279–308 行，Cached/CachedSnapshot 第 1628、1928 行，Cached/Managed/ManagedDataCrawler 第 1148、1631、1732 行，StringTools 第 123 行及 Editor/Utilities/ArrayTools 第 174 行。工具独立实现，未经官方解析器逐对象比对。
- 本次对象头 16 B、指针 8 B、数组头 32 B。按类型描述处理继承字段、内嵌结构、数组、装箱、直接类头和 vtable 间接引用。字符串按对象头加 6 加两倍字符数，数组按头与元素步长。按引用类型槽遍历，不扫描任意指针，不保证覆盖栈、线程局部、引擎隐藏引用、失联对象，GCHandle 可能含弱引用。浅大小未额外对齐，不能替代分配器实占、GC Used、原生引用图或支配树。
- managed_types.csv 为类型浅大小，categories.csv 按名称与程序集启发式分组，两表分别守恒。reference_edges.csv 汇总已解析非空引用，native_types.csv 汇总快照原生对象列。reachable_top.csv 按每个起点组取前 30 种。root_sets.csv 按指定来源组合互斥分桶，Other sources 表示已恢复且上述选定来源未命中。单来源仍可能被未选定的其它根持有，不能推导移除某个字段的可释放量。
- [test_container.py](test_container.py) 以临时合成格式样本检验跨块、共享、重复句柄、循环、数组、装箱与结构体解析，通过。该样本仅测试解析器。[compare.py](compare.py) 已对上述三份实测结果校验对象及字节守恒、引用计数、原生计数，并读取本机 GC113/frames.bin 核对干预窗口。
## Editor 对照

### 首次进入 Play 前

C:/MWPerf22/editor113/edit.snap，独立编辑器 PID 89632，Unity 日志 Audit edit snapshot True、MemoryCapture 890 ms。此轮编辑器在产出 Play 数据前已退出。[编辑态结果](editorEdit/summary.json) 与其余 Player 快照使用同一只读解析器。捕获标志 3。该样本是在编辑器加载之后、正式进入运行态之前取得，含编辑器启动及导入产生的临时对象，不能当作充分空闲并收集后的基线。

|指标|实测|
|---|---:|
|GC 已用 / 保留 B|641380352 / 744230912|
|VM 区段 B|57630288|
|恢复的托管对象 / 浅大小 B|110161 / 9293308|
|GCHandle 已解析 / 总数|1116 / 1303|
|已用减可达浅大小 B|632087044|
|Unity 原生对象 / B|4626 / 76095087|
|TotalUsedMemory / GraphicsUsedMemory B|849294592 / 23521169|

[来源](editorEdit/reachability.csv) 中由 Editor 命名空间或程序集的 1462 个静态引用可达 80689 个对象共 7611494 B。Config.Excel、Spine.SkeletonData、HomeRuntime 起点均为 0。托管单类最大为 System.String 30373 个、2501812 B。原生 Texture2D 108 个、43368714 B，Shader 158 个、15674496 B。GC 保留与堆区段总字节相同，恢复对象区间未见相邻重叠。解析遇到 209 次无法识别的类型头，187 个 GCHandle 未解析，事件数不等于对象数。该图只能表述已恢复部分。运行前已有约 612 MiB 的 GC 已用读数，尚不能将差额归为编辑器实际存活对象、业务配置、垃圾或泄漏。

### 同一 Editor 进程前后对照

第二轮隔离工程 D:/mwperf22/client，PID 14616，第 113 章。只配对 C:/MWPerf22/editorPlay 下 [edit.snap 聚合](editorPairedEdit/summary.json) 与 [20.snap 聚合](editorPlay/summary.json)。编辑态捕获耗时 904 ms，Play 捕获耗时 1348 ms。第 12 步确认 Home，运行态快照在 GameView→SceneView→GameView、开启和关闭 Profiler、完整清点之后。Profiler 已关闭，但其占用仍高。编辑态样本在启动初期，Play 过程中可能发生脚本域重载，两张图的差额不是同一批对象的生存跟踪。

|指标|编辑态|主城运行态|变化|
|---|---:|---:|---:|
|GC 已用 B|614875136|818782208|+203907072|
|GC 保留 B|727937024|1076858880|+348921856|
|托管图对象数|97444|1066141|+968697|
|托管浅大小 B|8765950|85303729|+76537779|
|已用减浅大小 B|606109186|733478479|+127369293|
|已解析 / 全部 GCHandle|1103 / 1288|20843 / 21028|各缺 185|
|静态引用|2847|3905|+1058|
|原生对象数|4620|19961|+15341|
|原生对象大小 B|76000312|833416702|+757416390|
|GraphicsUsedMemory B|23456097|471935450|+448479353|
|ProfilerUsedMemory B|2431056|142378352|+139947296|
|TotalUsedMemory B|820286132|2344236441|+1523950309|

**可核实 Editor 托管高水位，不能把高水位全部归为游戏常驻数据。** 编辑态即有 586.39 MiB GC 已用，运行态快照时 780.85 MiB，采集帧 #4250 达 1011.53 MiB。图中已识别对象浅大小约 8.36→81.35 MiB。同一进程的两张图各有 205 次无法识别类型头，漏掉的句柄或字段可能连向大子图。仅这一组快照不支持把 733478479 B 差额全部归为未收集垃圾。建议下一轮在同一编辑器中分别对充分空闲、域重载后、完成一次标记收集、关闭 Profiler 释放历史后各自采样，分开比较已用、保留、根覆盖率与类型图。

- [主城来源](editorPlay/reachability.csv) 中 Config.Excel 143 个静态引用可达 514144 个对象、38758420 B，和 Development 主城相同。Spine.SkeletonData 68 个起点可达 18770652 B，UISystem 22643254 B，HomeRuntime 21501992 B，HomeVillageSave 469264 B，TaskCollectionEntity 491452 B，FightReport 83596 B，MiniwowStore 静态 61512 B。
- 编辑器静态引用可达范围从 7799176 B 到 31573239 B。按 [来源组合](editorPlay/root_sets.csv)，运行时有 18437604 B 也被 Spine、采集器、UI、HomeRuntime 和 RuntimeManager 到达，另有 3044628 B 被同组除 Spine 外的来源共享。仅命中编辑器这一选定起点组的部分为 9774637 B。三者不能作为独占预算。
- [原生对象](editorPlay/native_types.csv) 以 Texture2D 1187 个共 538967292 B、RenderTexture 10 个共 141674032 B、TextAsset 282 个共 61035573 B、Shader 207 个共 32271667 B 为主。第 19 步清点同为 19961 对象，图形驱动计数与快照 GraphicsUsedMemory 同为 471935450 B。图形计数与原生对象大小口径重叠。快照总使用量还含编辑器及 Profiler 等，不能拿工作集或逐帧 GetTotalAllocatedMemoryLong 直接配平。
- python -B compare.py 已额外校验三份 Editor 聚合，类型表、来源组合、原生对象和引用计数均守恒。两份配对图均未见相邻对象重叠，GC 堆区段字节和均与保留值吻合。[独立帧复核](../review.md) 对照了相关帧边界。快照读取器仍由本分析者编写，守恒检查无法证明完整性。
