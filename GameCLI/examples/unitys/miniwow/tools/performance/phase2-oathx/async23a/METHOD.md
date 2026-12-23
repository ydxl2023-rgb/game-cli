# 单后台任务 · 测量边界

本批只验证 Windows x64 Mono 非开发 Player 的 Bundle 启动。沿用同日 cfg23a 的全新隔离工程、公司标识 MWCfg23a、发行 Bee 响应文件及同一份配置包，独立二进制放在 D:/mwasync23a，C:/MWCfg23a 下每次新建标签。正式源码和项目资源不改。启动前、每次运行前后和结束对照双份备份及外部 SHA-256，原 Editor 保留。仅用合法第 113 章检查点。无强制 GC、清缓存或修改时间。原始日志和逐帧证据本机保存，数据库及注册表不打包。

## 启动链

development 与产品都先反序列化再设置 Config.Excel 字段。产品的 GamePlugin.Startup 先设置 running、展示启动背景，通过 TryLoadConfigFilesAsync 和 XCoroutine 等待加载。只有 complete(true) 才执行 InstallEntities 和 InstallSystems。Unity 本地目录分支是 Editor 专用，本批未修改和验证。漂移检查 560 项有 205 项变化，未刷新索引。

[隔离原型](async.inc) 从 bundle.LoadAllAssets 已返回后开始，主线程取类型和 byte[]，一个 Task.Run 按原顺序反序列化为局部字典，无 Unity API。协程等待时每帧检查一次完成状态，不在解析过程中写 Config.Excel。返回后检查 running 和 startupGeneration，确认成功及名称、数量、字段类型完整，主线程在同一帧依次设置全部字段，随后调用成功回调。失败时不进入实体和系统安装。字段顺次写入不提供跨线程原子性。SetValue 自身中途失败、进程取消、重复启动和关停后重启不在本次故障覆盖内。

## 观测与复算

- [构建](build.py) 仅在外部输出目录编译。B1 为原同步逻辑，B6 为单任务。两版均嵌入 [时间点](StartupTrace.cs) 和相同的帧末观察器。Tick 只查询 UILogin 实例是否已登记，不能证明画面完全显示或已经可交互。安装前的 Update 入口保持原样，避免掩盖潜在读表。退出时对全部表按同一 Newtonsoft JSON 序列化后比对哈希与行数，校验不计入启动窗口。
- 独立故障与延迟版本 A3/A4 通过 [Watch.cs](Watch.cs) 使用 Unity 随附 Mono.Cecil 在隔离 Assembly-CSharp.dll 中将每条直接 ldsfld 指令替换为同类型取值函数。函数先记录调用再原样取值，不拦截或等待。覆盖 [1,388 个位置](sites.tsv)，143 个字段。标记 Ready 的位置为全部字段设置后、InstallEntities 之前。反射、其他程序集、原生访问和未触发的分支不在保证范围。B1/B6 没有逐指令埋点，不能用它们的 reads=0 判断业务没有读表。
- A3 在解析前额外等 4 秒。A4 在解析第 72 个配置对象后注入异常，只检查登录是否出现，随后退出。均仅为验证，不能用来衡量性能。原始压缩包见本机 raw 目录，指纹见 [hashes.csv](hashes.csv)。
- 方法时间使用 Stopwatch。最大帧取从加载开始所在帧到发布完成所在帧的所有相邻 LateUpdate 间隔，含帧内其他工作。中间帧单独排除首尾。内存按帧末采样，主线程阻塞期间采不到中间峰值。用户若关注等待动画，当前只确认渲染和更新继续，未录屏确认动画，也未新增进度条。
