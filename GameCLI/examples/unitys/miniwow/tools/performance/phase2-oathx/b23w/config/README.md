# Miniwow B3 配置启动

## 来源与边界

优化入口为 [GamePlugin](../../../../../client/Assets/Scripts/GamePlugin.cs)。[第一阶段](../../../phase1-game/p123a/BASELINE-A.md)记录的单帧配置耗时约 1788 ms。[cfg23a](../../cfg23a/README.md) 进一步确认反序列化占 96.49%～97.01%。本批重放其 recheck.py，12 轮共 1287 条逐表计时与原始记录一致。[async23a](../../async23a/METHOD.md) 已验证在同一份 Bundle 上顺序后台解析，原型未处理提前装配拦截、发布失败回滚和停机期间的任务。当前用户明确批准正式集成，覆盖旧版仅诊断的范围。JSON、生成代码、Excel 导表和资源分组保持原样。

本批漂移结果见本机 ../raw/drift.json。复核 development 的 GamePlugin.Startup、TryLoadAsyncConfiyFiles、ReadConfigFiles、TryGetExcelFields、InstallEntitys、InstallSystems 以及目标工程真实版本。沿用 cfgBundle、bundleSource、Config.<资源名>、IConfigData.GetName/GetData 和 public static readonly 字段。Miniwow 的 tools/e2cs/Utility.cs 将类型名首字母小写，CSharp.cs、Language.cs 生成 int 键的字典表及只读接口。实际 143 个名称映射一致。当前目标 XAppConfigure 仅声明 GamePlugin。未刷新共享源码学习索引。

## 启动、发布和回退

- XApp.RunHotfixAssemblys 通过 XPluginManager.LoadPlugin(Type) 安装插件，随后 Startup。Installed、Loading、Ready、Failed 和 Stopped 分开。加载中或就绪时重复 Startup 接受原请求。失败后允许重试，关闭后可重新安装。UnloadPlugin<T> 只调 Uninstall，故产品 Uninstall 也走幂等 Shutdown。Type 及全部卸载路径既有 Shutdown 保留。
- XApp.Update 先推进 XRes，再推进插件与事件队列。等待期间保留 base.Update 的延迟移除和启动背景。实体管理器只在完整发布后 Update。外部 Load(Type) 在访问 functionSystemConfig 前检查就绪，Load<T> 与 RuntimeSystem.DoLoadAsync 走同一路径。等待时无已装配业务订阅者。按原顺序安装实体，再根据 InstallOnStartup 加载系统。LoginSystem.OnLoginOpened 仍在页面刷新成功后隐藏启动背景。登录切换和 Home 恢复不重新装配配置。
- 主线程在 XRes.LoadBundleAsync 回调内执行 LoadAllAssets，异常在回调内捕获，让 XRes.DoLoadAssetBundle 正常执行配对的 DecRef。没有回调时在协程结束后报缺资源。Editor Local 通过 AssetDatabase 取资源，运行时两种来源共享同一异步链。MiniwowSessionProbe 和 MiniwowBattleGatheringGeometry 反射调用的同步 ReadConfigFiles(Assembly, Object[]) 只为 Editor 停止状态下的预览保留，复用同一解析器和发布检查。
- Unity 主线程取每表类型、独立 byte[]。Task.Run 仅接收 ConfigBatch.Parse 方法，不捕获插件或 Unity 资源。按原顺序解码，取完字符串即解除对应输入数组引用，finally 清除其余输入。Newtonsoft.Json 的默认反序列化器复用一次，保留尾随数据检查。ConfigReader 在读键时拒绝重复顶层成员和重复数字主键，避免 Dictionary 静默覆盖。保留表内合法 null 字段，拒绝缺失数据、null 行和错误表名。发布前按 Miniwow 的启动契约校验 functionSystemConfig，要求 Master、Login 均可用，并逐项验证启动安装类型。后台异常由批次捕获，主线程在提交前报告。停机设置 volatile 取消标志，正在解析的单表可完成，后续表跳过。旧协程检查代次后退出。XApp.ShutdownRuntime 停止全部协程也不会让解析异常变成未观察的 Task 异常。
- 主线程检查字段全集、表数量、名称和类型。全部通过后在同一调用栈依次写入，保留旧值并在异常时逐一恢复。恢复本身出错会记录并继续尝试其他字段，仍拒绝启动。装配异常调用 Shutdown 清理已安装系统和实体，下次 Startup 重新获取配置。发布不跨帧，不改变静态字段 API。此保证依赖业务经现有装配入口在主线程运行。保留公开生成字段时，无法为任意外部反射或并发读取提供多字段原子性。停机沿用原配置保留语义，下一次成功发布前不放行业务。
- 实查 Miniwow 运行时手写源码，仅 GamePlugin 反射枚举 Config.Excel，两个依赖 ReadConfigFiles 的调用方均属 Editor 工具。分别读取 C3、N3 的 124 个 Managed DLL，其他 123 个没有 Assembly-CSharp 引用或 Config.Excel 类型引用。直接读表监测覆盖同一主程序集的 1388 处，不能把结果外推到未来原生调用、未执行分支或任意动态反射。

独立回退只涉及该 GamePlugin.cs。先核对工作区 SHA-256 和后续修改，再反向应用本批变更，修改前内容保存在 ../raw/mirror/project/Assets/Scripts/GamePlugin.cs，摘要见 C1.json 的 production。其他文件及数据库无须还原。回退恢复同步阻塞、等待期实体更新、旧逐表写入及旧卸载契约，需复测冷启动和进入主城。

## 复核和运行方法

- [inputs.py](inputs.py) 核对 cfg23a 按表输入、async23a 全部成功轮次的配置窗口最大帧及序列化摘要、C3 读表位置。结果 [tables.csv](tables.csv) 共 143 表、102291 行、57394543 B，含 49 个嵌套空值、29966 个浮点词元、212495 个数组。keys 为按原序连接原始主键的摘要，player 是同步 Player 值按 Newtonsoft.Json 序列化后的摘要。逐表比较包含字段值、键、空值、数组顺序和浮点序列化表现，不能证明未序列化成员或原始格式逐字节相同。
- [offline.py](offline.py) 使用本批 A1 的 Bee 发行编译参数和独立 x64 Mono，在新目录运行 [ConfigCheck.cs](ConfigCheck.cs)。正式入口源码 SHA-256 为 66e926c3c1c5470919097799f00780eca2dd912a13650ef8f23ac968e2df841b。与同步 Player 对比逐表摘要及行数全部一致。拒绝重复数字主键、重复根名称、null 表及 FunctionSystemConfig 的 null 行。本机证据 ../raw/parser4/，独立 Editor 条件编译 ../raw/editorcfgN/。UIGrowthTrial 和 RecruitCallingView 仍有历史 CS0108。未操作用户 Editor。
- 当前 GameCLI 全项目 verify code 通过，GamePlugin 的 OX017 指向条件分支，已分别编译 Editor 和 Player。verify architecture 仍有 10 项预处理分支和 1 项 MiniwowStore.cs 对 TaskSystem 的历史引用，与第一阶段 A6b 的 issues 完全一致。日志 ../raw/Nconfig-code.json、../raw/Nconfig-architecture.json。前一次代码检查期间其他源码变动，原失败记录也保留。
- [build.py](build.py) 从本批隔离工程 A1 的发行响应文件增量编译 C1 至 C6、N2、N3、N4、N6。除 GamePlugin 源码和诊断探针外使用同一份 A1 输入，不带 B1 修改。C1 使用开工镜像，C2 使用旧候选。C3 用 Cecil 记录读表，C4、C5 分别为异步和同步分配诊断，计数器按原生线程区分主线程和解析线程。C2 至 C4 的旧候选缺少启动系统完整性检查，保留历史结果。N2、N3、N4 为补齐检查后的正式候选及相应诊断包。C6 和 N6 用作同步和新版异步录像。各包摘要见同名 JSON。仅在全新输出目录执行，旧产物不能覆盖。
- 主操作者用 ../suite.py config 串行运行。场景为同一合法第 113 章检查点、进入 Login、发送正常进入请求、确认 Home、关闭正常弹窗并清点。轮次按运行顺序执行，在各条件组中按时间先后逐一匹配。首次为进程和数据库全新，未清空系统文件缓存。热启动只使用同标签上次正常退出的隔离库。录像使用第一阶段原生回读和编码工具。早期 cfgfilm 尺寸切换时中断，cfgfilms、cfgfilmn 按实际尺寸分段并保留 pts.tsv。录像、重启、故障和分配包均不计入首次性能配对。
- [ConfigProbe.cs](ConfigProbe.cs) 在 LateUpdate 记录首个已激活且可交互的 EnterClick 按钮中心射线命中。真实点击时序仍需结合实际操作和审片。Windows 前台 PID 每帧采样至首次命中，系统进程和窗口可见性约每秒采样，Unity focus 和绘制计数取逐帧文件。同步阻塞中间的前台状态只能看 OS 采样。
- N3 在旧任务已解析但尚未返回时关闭并立即重启，让旧任务迟到。随后依次注入第 72 张表 JSON 截断、缺表、重复表、错误名称、重复主键、错误字段类型、发布前异常、第 72 次写入后异常、空行、重复名称、空系统表、缺 Login、启动类型不存在。每次检查没有 Login、Master，143 个静态字段与原引用一致。随后实体安装完毕时抛出装配异常，检查已清理后重试。最终轮额外延迟 4 秒。每个启动代次都尝试重复 Startup 和两个早期 Load 重载。测试仅在隔离包插桩。
- [verify.py](verify.py) 从 C:/MWB23w 下指定标签复算启动窗口，需同时保留对应的保护记录。配置起点为资源提取开始，终点为全部发布完成，最大帧取覆盖起止帧的相邻 LateUpdate 间隔，含同帧其他工作。等待帧去除首末帧，P95 取最近秩。托管与 Unity 内存来自帧末读数，主城取退出前一秒中位，进程工作集和私有提交分别列出窗口内采样最大值、就绪帧末后首次采样、退出前两秒中位和整轮采样最大值。均为观测值，不能等同全过程峰值。分配探针按对象大小累加，不包含原生内存、全部对齐开销或其他线程。
## 复算及配对

具体轮次、配对、故障与采样限制见 [RESULTS.md](RESULTS.md)。在本目录运行 `python -B match.py cfgs1 cfgs2 cfgs3 cfgs4 cfgs5 cfgs6 cfgs7 cfgn1 cfgn2 cfgn3 cfgn4 cfgn5`。已重启的标签自动取 previous。读数依赖本机原始目录、前后保护记录和 async23a 原始同步摘要。OS 时间以最后一次退出动作写入修正，误差含写盘和采样延迟。无法据此证明两个采样点之间前台进程未改变。[archive.py](archive.py) 只按白名单归档测量文件，排除数据库和偏好。输出以独占方式创建，复测应换新目录。
