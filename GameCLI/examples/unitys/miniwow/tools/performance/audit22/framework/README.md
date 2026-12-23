# Oathx 调度、托管分配与历史帧率专项

2026-12-22。范围为 Miniwow 工作区读到的源码（HEAD af6b07b93，有未提交改动），不改客户端、框架、Unity 工程、存档或既有证据。独立运行 x64 Mono 控制台和 .NET Roslyn。Unity 仅由主采样者操作。代码位置相对 client，业务简称以 Assets/Scripts/Systems 为起点，框架简称以 LocalPackages/com.oathx.{模块}/Runtime 为起点。

## 可直接用于决策的结果

- 历史约 11 FPS 的 Editor 有清晰的空闲等待特征。低速组在进入游戏之前就出现约 100/200 ms 的调度，日志 Application.Idle 占整轮的 42.7%～64.1%。用它比较不同调度组的业务 FPS 会误导。
- 当前源码重编三次，独立 Mono 中 143 张表合计 102,291 行。预先读取各自文件后，UTF-8 解码、类型查找、JSON 转换、字段映射共分配 266,316,720～266,539,200 B，计时之和 1,039.579～1,432.935 ms。仅做静态配置图遍历可达 514,122 个对象、38,757,892 B。独立 Development Player 同章主城实拍 Config.Excel 143 根可达 514,144 个对象、38,758,420 B。两种方法差 22 个对象、528 B。详见[快照实测](snap/README.md)。
- QueryEntity 成功路径的 Type.Name、事件模块逐个取名会分配。独立调用测得空调度本身零分配。先按业务帧内次数评估，不能把累计分配当成当前持有量。
- 源码确认 CaptureDispatches 只在 HomeScene 创建角色定义时使用。每帧更直接的候选是 CaptureRoutes 元组数组、医院和旅店的两轮访问副本及 ToDictionary，还有空闲计时、税收和装备状态投影。运行排名应以现场插桩为准。

## 历史 11 FPS 和 60 FPS 的分离

[historical.py](historical.py) 用历史目录 D:/MWBuild-20261222 的八份 frames.json 与 [既有归档](../../../../outputs/sqlite-save) 逐字节校验，同一组前后版本的分辨率、画质、目标帧率和已归档三项输入哈希相同，本工具没有打开存档。共 12,369 帧，78 个窗口。验证帧号连续、FPS = n × 1000 / 总毫秒数、最近秩 P50/P95/P99、累计 GC 分配，与原 frames.csv 相符。指纹见 [history_inputs.csv](history_inputs.csv)，复算值见 [history.csv](history.csv)，原日志行号见 [idle_evidence.csv](idle_evidence.csv)。旧数据中 after 为任务顺序修正前的 SQLite 版。历史对照不能当成本轮版本跑分。

|运行目录尾号|版本和待机窗口|帧数|FPS|P50 ms|距100/200 ms 不超过5 ms 的帧数|Application.Idle 整轮总时长及占比|
|---|---|---:|---:|---:|---:|---|
|172037|before 普通|73|12.105|99.166|29 / 14|58.59 s，54.4%|
|171856|after 普通|69|11.247|99.389|18 / 21|61.47 s，64.1%|
|172235|before 41 章|77|12.816|99.182|45 / 4|41.94 s，42.7%|
|172416|after 41 章|360|59.998|16.604|0 / 0|无该统计行|
|173107|before 15 章|77|12.724|98.990|41 / 6|46.97 s，47.6%|
|172821|after 15 章|71|11.781|99.058|25 / 16|55.17 s，53.0%|
|173807|before 20 章|359|59.723|16.508|0 / 0|无该统计行|
|173950|after 20 章|360|59.998|16.692|0 / 0|2.556 s，3.2%|

普通 after 的 69 帧正好分为 30 个 <10 ms、18 个约 100 ms、21 个约 200 ms。该进程 Application.Tick 973 次，Idle 965 次、均值 63.7 ms。FrameRun.Tick 整轮总计仅 167 ms。41 章 after 相同目标帧率和质量下 Tick 43,254 次，FrameRun.Tick 累计 1.131 s。两者的 Editor 更新数并非渲染帧数。观察到的节拍与 Editor 等待匹配，支持将环境调度列为低帧的主要解释。不能从这组聚合计数精确分摊每一帧。

[旧采样代码](../../../sqlite-save/FrameRun.cs) 38、62–65、69–99 行经 EditorApplication.update 检查 Time.frameCount，使用相邻回调的 realtimeSinceStartupAsDouble。去重仅过滤同一个 Unity 帧内多次 Editor 更新，帧间仍包括 Editor 尚未调度 Play 的时段。旧脚本 [frame-run.ps1](../../../sqlite-save/frame-run.ps1) 隐藏启动非 batch Editor，进入 Play 前仅调用一次 Game View.Focus()。历史没有逐帧 OS 前台 PID、应用焦点、Scene/Game View、Profiler.enabled 或节能状态，隐藏启动也出现在快组。不能断定某个 Windows 电源设置或一次失焦就是原因。XApp.cs:173 设置目标 60，ProjectSettings/QualitySettings.asset:276 第 5 档 vSyncCount=1，ProjectSettings.asset:83 序列化 runInBackground=0。实际采样探针可改变后台运行设置，必须记录差异。普通 after 的启动阶段 59 帧中已有 49 帧约 100 ms，尚未点击登录。41 章 after 启动 P50 16.63 ms。60 目标与实际 60 不是同一概念。

### 长帧辨别

[历史所有超过 50 ms 的记录](historical_long_frames.csv) 给出帧号、阶段、最后一个主线程标记、分配、GC 差及前后各一帧的最大主线程标记。未过滤异常值。

|组|>50|>100|>500|>1000|
|---|---:|---:|---:|---:|
|before / after|503 / 476|254 / 260|1 / 2|1 / 1|
|before-late / after-late|673 / 14|192 / 8|7 / 3|2 / 2|
|before-trade / after-trade|504 / 447|196 / 235|3 / 3|2 / 1|
|before-recovery / after-recovery|12 / 10|9 / 7|3 / 4|2 / 3|

- 八轮第 3 帧均为 1,293.09～1,600.12 ms、约 315.3～315.7 MB 分配、GC 增量 2。当前配置离线测试与这个规模一致，不能以离线复现代替历史帧栈。
- 旧 41 章第 86 帧 2,211.001 ms、593,682,668 B，GC +4。SQLite 41 章第 335 帧 1,806.042 ms、407,977,067 B，GC +3。均在登录至主城窗口。单独 SQL 插桩的首次建库时间不可直接从该帧扣减。
- SQLite 20 章 #693、#1215 分别 1,350.508 与 1,327.572 ms，邻域主线程标记最高 57.734 和 17.874 ms，均无观测 GC 次数变化，分配约 131 KB。两次随后均有短帧。缺全线程时间线，无法认定由 SQL、GC 或探索归程阻塞。#1215 所在阶段开始和结束探针均看到相关英雄在家。
- 41 章 after #3922 升级重试窗口约 658 ms。该 Editor 进程探针回调本身峰值 644 ms，探针在窗口边界同步触发实际业务。需独立划分回调耗时，缺逐帧映射，不将两者强配。

## 配置表实例和真实字节

[FrameworkProbe.cs](FrameworkProbe.cs) 和 [run_mono.py](run_mono.py) 使用本机 Unity 2022.3.61f1 MonoBleedingEdge/EmbedRuntime/mono-2.0-sgen.dll。三份独立进程 source、source2、source3 直接编译当前生成代码、Core 相关文件及 Entity 源码，输入包括整个 Jsons 目录的 143 个 .bytes，共 57,394,543 B。文件顺序按路径 Ordinal，计时从读完本表文件到完成字段写入，包含首表首次启动 Newtonsoft 的影响。排除 File.ReadAllBytes、Unity TextAsset.bytes 的原生跨界复制、资源加载和挂载、业务初始化、静态图遍历。三轮 source、source2、source3 的累计毫秒分别为 1432.935、1096.190、1039.579，线程分配为 266425152、266539200、266316720 B。initial 为旧版诊断器直接链接缓存框架 DLL 的首次探索，保留原始结果，未混入汇总。

与 GamePlugin.cs:358–396 相同，按 Config. 加资产名查类型，通过 UTF8.GetString、JsonConvert.DeserializeObject、IConfigData.GetData 和 FieldInfo.SetValue 写真实字段，检查无缺表及重表。独立程序使用文件读取，未启动 XApp。以所有 Config.Excel public static readonly 字段为根，引用身份去重，递归实例字段及数组。结构体已包含在容器浅大小内，临时反射装箱不计。mono_object_get_size 由当前 Mono 内部函数直接返回，测试校验两个不同长度 byte[] 的大小差。未加分配器碎片、对象对齐、类型元数据、反序列化库静态缓存和原生资源。共享对象归 Ordinal 顺序第一个根。三轮 roots.csv、types.csv、输入 hashes.csv 完全一致。见[按表汇总](config_summary.csv)、[类型明细](source/types.csv)、[完整指纹](source/hashes.csv)。

|静态根|记录数|新可达对象|浅大小 B|加载中位分配 B|中位 ms|
|---|---:|---:|---:|---:|---:|
|manorAuraConfig|8991|134864|7235468|29057800|64.264|
|towerHeroConfig|7050|35253|5255476|44134800|81.581|
|fightWaveConfig|5527|71806|4220884|19524880|50.077|
|fightModelConfig|10867|10870|2012056|24894272|90.259|
|fightModelSkillConfig|10867|33465|1836044|6081728|16.823|

Int32[] 154515 个、15785588 B，List<int> 206275 个、8251000 B，System.String 47830 个、3170060 B。具体引用链例如 Config.Excel.towerHeroConfig → Dictionary entries → TowerHero.AttributeIDs / AttributeValues → List<int>._items → Int32[]。生成代码 Assets/Scripts/Config/client/TowerHeroConfig.cs:41–49、71–78。Config.FightModel 单实例较大，10867 个、1521380 B。表常驻合理性取决于真实业务访问，单凭占用排名不能判为未使用。优先去掉不必要的启动临时复制，保留现有表顺序和可见性契约。

## 调度与事件微基准

独立 Mono，三进程各预热 2000 次，每项 50 批，每批 2000 次，累计 30 万次。P50、P95 为批内平均每次耗时的最近秩，包含 Action 调用，不是单次最坏情况。单位 ns。主线程字节为 GC.GetAllocatedBytesForCurrentThread 差值，不强制回收。详见 [call_summary.csv](call_summary.csv) 和 [source/calls.csv](source/calls.csv)。

|受测路径|B/次|P50|P95|
|---|---:|---:|---:|
|对照赋值|0|1.50|1.55|
|typeof(XEntity).Name|40|95.45|117.65|
|QueryEntity 成功|40|142.70|148.75|
|TryGetEntity 常量键|0|38.25|48.60|
|9 个空实体 Update|0|122.15|128.95|
|空插件管理更新|0|17.30|21.95|
|HasEvent / Trigger|32 / 32|131.95 / 309.20|141.05 / 338.30|
|FireEvent 扫 1 / 24 个模块|64 / 800|479.60 / 2598.05|537.50 / 3746.95|
|Post 后立即清队列，24 个模块|800|2664.30|4248.65|
|同上，新建 Pulse|816|2634.80|4587.20|
|Enum.Equals 枚举实参|24|17.20|17.90|

空模块、Pulse 引用事件、9 个空 XEntity 是独立框架夹具，未创建业务进度。一个模块订阅，其他无订阅。名称长短影响字符串大小，24 不是 Miniwow 的实测安装数。HasEvent 及 Trigger 均重新取运行时名称，1 个订阅的 Fire24 正好对应 25 次每次 32 B。TryGetEntity 与 QueryEntity 缺失行为不同，不能机械替换。GameRuntime.cs:41–50 的 Enum.Equals 可能装箱，枚举夹具只证明机制，须从实际运行栈确认是否高频。

### 实际调用与引用边界

- development 的 XApp.Update → XRes.Update、XPluginManager.Update，目标沿用。GamePlugin.cs:65–72 先 base.Update 清待移除模块，再按 running 更新实体。参考工程 Update 还有 RPC，实体先于 base，产品为离线、无 RPC。XPluginManager.cs:83–91 先遍历插件，再 DispatchEvents。与参考对比，本地 FireEvent 删除了 Editor 日志。参考与本地 XEventDispatcher、XEventModule、XEntityManager、XEntity 文件相同。索引检查 stale，未改共享基线。
- XEntityManager.cs:200–205、313–320 仅推进 EveryFrameUpdate；共 9 个 Startup,true 标注，HomeEntity.cs:133–136 逐个推进 actors.Values。ActorEntity.cs:125–187 对未初始化、停住、无运动阶段、零输入等早退。其余 8 个没有业务 Update 覆写，默认 XEntity.cs:557–563 仅遍历组件。没有发现 RuntimeSystem 全体逐帧 Update 机制。GameRuntime.cs:102 与各 MonoBehaviour 和协程另行驱动。
- XPluginManager.cs:151–207 立即事件逐插件派发，队列为静态 Queue<IEvent>，Post 用 Contains 检查再入队，队列增长时可能线性扫描。XEventDispatcher.cs:135–144 对每个模块调用 HasEvent。XEventModule.cs:222–275 取类型短名查字典并同步遍历；回调中还可触发嵌套事件。XEventModule.cs:289–330、388–394 为委托和注册建立对象，属于订阅阶段成本。RuntimeSystem.cs:10–27 保护重复激活及失败回滚。GamePlugin.cs:95–172 泛型、运行时类型入口统一，卸载先停用并 Uninstall，再延迟移除，批量退出才 Values.ToArray。
- 22 个 System 共 362 处泛型订阅文本，均有一处 UnsubscribeAll，未见同一系统同一事件同一回调文本重复。BuildingPanelTextLayout.cs:101–111 另有两个不同控件的 Subscribe / Unsubscribe，排除在该数量外。见 [subscriptions.csv](subscriptions.csv)。XEventModule.cs:372–379 清 listeners 和回调，registerListeners 要到 Reset 才清。独立同一实例重复激活、派发、停用、再派发 30 次，停用后活跃类型 0、旧登记 ID 30，实际仅收到 30 次回调。详见 [listeners.csv](source/listeners.csv)。正常 GamePlugin 卸载会释放模块，单凭 ID 数不支持产品泄漏结论。Development 113 拍到 341 个 XTiggerEvent，和同阶段 341 个登记 ID 相符。
- UI 当前查找 UISystem.cs:820–829 自后向前遍历 currents 并判断存活对象。RuntimeManager.cs:44 用 Type 查字典，无取名。HomeRuntime.cs:72–77 → HomeVillageRuntime.cs:101–133 按顺序处理退场、显示、导航、派遣、收税、交易、旅店和医院。同帧中间事件可能提交新状态，缩小投影需保留读数时序。HomeRecruitRuntime.cs:29–57 遍历当前配置 57 行，逐行按资格更新显示，路径只在路线首次接受时计算。HomeRuntime.cs:141 非零输入重复 FireEvent；HomeResidentGuide.cs:155–162 无引导即返回。不能缓存跨帧的可变委托或移除本应触发的取消。
- HomeScene.cs:487 仅创建角色定义时 CaptureDispatches。HomeExploreDispatchRuntime.cs:59 使用 HomeVillageEntity.cs:1446 的 CaptureRoutes，非空分配每英雄值元组的数组，供到达时状态可能改变的同步事件安全遍历。路线身份及阶段发生改变才重算路径。AdvanceDispatches 先 NeedsDispatchUpdate 成立再 Candidate。不要把导出探针或历史旧版深复制归到现有每帧路径。
- 旅店和医院分别在 RetireRoutes 与 Tick 两次 Capture...Visits().ToDictionary，HomeInnRuntime.cs:46、58、75，HomeHospitalRuntime.cs:53、68–72，HomeGraveyardRuntime.cs:48、65 也会捕获。各自 HomeVillageEntity.* 的 Capture...Visits 调用 Values.Select(VillageCopy.Copy).ToArray。HomeInnRuntime 非服务分支另查税和医院，Hospital 的 RemoveWhere 与 Any 捕获局部变量。无变化时也存在构建容器的候选成本。
- 协程另列。TaskSystem.cs:143–165 每帧驱动引导，任务达成并非每帧全量轮询。已到期但页面不可用时 StartDueDialogue:323–326 可反复发询问。HospitalSystem.cs:365–390 与 InnSystem.cs:449–471 每 0.1 游戏秒构建购买和待税 ID 的 Concat/Distinct/ToArray，并重新 new WaitForSeconds。ExploreSystem.cs:254–281 复用 0.1 秒等待，但重新取购买数组、推进事件和派遣。GraveyardSystem.cs:184–195 复用等待且刷新页面。ShopSystem.cs:104–117 约每真实秒检查，RecruitSystem.cs:787–801 约每真实秒重建等待对象。真实频率受帧率和时钟影响。

### 源码覆盖边界

[survey.ps1](survey.ps1) 使用 .NET 10 Roslyn、当前 Editor 响应文件的宏及引用、实际 Assets/WidgetGenerator.dll，绑定 674 份源码，生成 128 棵语法树，0 绑定错误。业务手写方法及 SQL 运行文件按 MethodDeclarationSyntax 遍历，排除配置和 VM 生成代码。3921 个方法，65 个根（29 Update、29 LateUpdate、0 FixedUpdate、7 个 Runtime 状态 Update），直接符号调用图可能触及 969 个方法。见 [sources.csv](sources.csv)、[binding.txt](binding.txt)、[入口及路径](update_methods.csv)、[候选位置](update_sites.csv)、[分类](categories.csv)。静态可能路径中有 141 个装箱转换、170 个匿名函数节点、152 个其他 LINQ 调用、42 个 ToArray、6 个 ToDictionary、13 个 QueryEntity。扫描含条件分支和匿名函数体，未解析完整事件、虚派发、协程、访问器、构造函数或原生调用。单一语句可含多种节点，名称匹配可能宽泛。不能据此认定分配、次数或调用栈。

## 建议与验收

|编号与等级|现象、来源及证据|建议与潜在收益|难度、风险与依赖|回归验收|
|---|---|---|---|---|
|FW01 P1 测量环境|历史普通 after 11.247 FPS，FrameRun.cs:69–99 与 Idle 日志显示更新等待|按前台、焦点、Profiler 状态分组，独立 Player 复测，排除环境误判|低，需固定画质、VSync、分辨率和档|帧号、真实墙钟、焦点变化、Idle 日志一并保留，禁止跨组声称产品提速|
|FW02 P1 启动|GamePlugin.cs:358–396 同步全表解析，三轮累计约254 MiB|优先测表级耗时和字节，验证复用读取缓冲、当前导出链可兼容的流式反序列化原型，目标减少文件转字符串峰值；无产品实测前不承诺绝对收益|中高，需确认 Newtonsoft 转换、Bundle/Local 两种来源，配置全部装好后才能启动系统|同输入逐表值、次序、缺表重表、失败回滚语义、登录可用时点、重启及冷/热长帧对照|
|FW03 P2 查询/事件|XEntityManager.cs:249–255、XEventModule.cs:224、241 每调用取名。微测 40 B、32 B|比较缓存泛型实体名、按实际事件运行时类型缓存短名。目标热身后查询零分配，消除重复取名|中，跨工程包，需独立授权包改动。禁止改变事件短名、IEvent 运行时派发、异常和顺序|验证 Query 缺失异常、派生事件、嵌套同步、Post 去重、停用重入和 30 次重开，检查业务帧净收益|
|FW04 P2 主城投影|HomeVillageRuntime.cs:101–133 及上述四处 ToDictionary；业务成本以主采样排名复核|无变化时先用内部只读标量判断，必要时复用局部只读投影，减少冗余复制|中高，业务状态可能在同帧同步更新，禁止跨提交缓存|同时覆盖到达、离场、已支付恢复、遮挡、重复请求、战斗打断、事务失败、重启。相同业务时序，稳定帧 GC 降低|
|FW05 P3 订阅统计|XEventModule.cs:372 与 Reset，30 次退订后仍有 30 个登记 ID|同时统计活跃 handlers、ID、模块实例，用根引用确认，避免误报|低，修改框架清理语义风险较高，先不改|模块卸载跨过延迟移除后再查，重复重进每次仅响应一次，旧根无持续增长|

本专项未发现有实证的框架 P0。问题分级只针对本文件，正式优化顺序结合独立 Player 的实际调用频率和占比。

## 复现

从本目录使用 PowerShell 7.6.9，历史目录和源码指纹须与报告输入相符。measure.ps1 必须提供新目录名，使用 CLR 临时目录保存独立控制台程序集。summarize.py 校验本次 source、source2、source3 的证据，复测如需比较新三轮可在独立副本选择对应目录。

~~~powershell
python -B historical.py D:/MWBuild-20261222
./survey.ps1
./measure.ps1 -Destination repeat1
./measure.ps1 -Destination repeat2
./measure.ps1 -Destination repeat3
python -B summarize.py
~~~

读者可先查看汇总和工具，无需启动 Unity。历史原始日志与快照只保留在本机隔离目录。
