# CFG-1 · JSON 配置加载诊断

2026-12-23，批次 cfg23a。仅测量既有 JSON 启动路径，未修改正式 Game、框架、Excel、生成器、序列化格式或加载时序。未制作二进制原型。本批没有优化前后收益结论。

## 测量边界

- 以第一阶段 p123a 实际工作区为准，Git e9e442fc9 加本地修改。全新目录 D:/mwcfg23a/client 拷贝 20,620 文件，与第一阶段收尾散列差异为零。公司 MWCfg23a，测试根 C:/MWCfg23a。仅在隔离环境改公司标识、加入强制选库保护和观测代码。复核源码学习索引，560 项中 205 项有漂移，未重置索引。development 的 GamePlugin.ReadConfigFiles 同样按类型反序列化及反射赋值。Miniwow 还检查名称、重复项、字段类型与覆盖数。
- 目标 client/Assets/Scripts/GamePlugin.cs 的 LoadConfigBundleAsync 在 XRes.LoadBundleAsync 回调执行 bundle.LoadAllAssets()，之后才开始 ReadConfigFiles，结束后再交给 complete。包加载、读盘、解压、主城载入、SQLite 导入都在本次方法计时之外。第一阶段第 5 帧 1787.5126 ms 是该方法墙钟时间，无法直接拆回历史帧的内部占比。这里在同一输入上重新实测。
- 计时从调用前到返回后。细分包括 TryGetExcelFields 和集合初始化、资源与类型查找、asset.bytes、UTF8.GetString、JsonConvert.DeserializeObject(text,type)、名称与目标字段查找、GetData、类型与唯一性校验、FieldInfo.SetValue。Config<T>.GetData 直接返回已有 Dictionary，字典和行对象的创建已在 DeserializeObject 内。反序列化段包含库内部元数据解析、类型处理、值转换、分配及期间的 GC 和调度耗时，不可全部归因于文本扫描或某一种反射。GC 列仅为相邻 GC.CollectionCount(0) 读数之差，不能换算停顿毫秒或认定某表单独触发。
- 逐表时间戳写入预分配数组，退出时输出，跨表循环衔接的微量开销计入下一表类型查找或末尾返回。纯计时版不安装分配探针。分配版使用第一阶段 AuditAlloc.dll 的 Mono 分配回调，只累计主线程对象大小，不含其他线程、原生内存和对象对齐等额外开销。累计值与峰值、存活字节和退出后泄漏是不同指标。
- Windows x64 Mono 非开发，Unity 2022.3.61f1，RTX 3050，D3D11，1080×1920、质量 5、垂直同步 1。单一操作者，独立工程通过 Bundle 检查器。A2/A3/A4 是本批本地目录名，依次是外层、逐表计时和逐表分配，均由同一 Bee 发行响应文件重编译。采用同一第 113 章检查点 7ca1b0071c681e95d7a79cfb157aabdeecdb8f8a103ca5706cc3f7e4698cdf55。每次首次启动都导入新隔离目录，重启使用对应上一次正常退出的隔离库。无强制清除 OS 缓存。首个 outer1 观测到 1080×1080，已完整保留并排除，outer1b 满足尺寸要求。
- 三次轮换顺序见 [队列](measure.py)。额外外层测量仅用于检查量级，前台状态存在差异，不据此推算探针开销或收益。测量时钟、GC、逐表顺序、聚焦状态、Windows 前台匹配次数与采样数见 [运行记录](results/runs.csv)。OS 每秒采样，不能代表每一帧。首个可操作时间不在本次测量范围内。

## 证据

[输入与指纹](inputs.csv) · [逐表汇总](results/tables.csv) · [步骤中位数](results/median.csv) · [逐次逐表明细](results/details.csv) · [插桩方式](instrument.py) · [计时器](ConfigSamples.cs) · [离线核验](recheck.py)。本机 raw/ 只打包白名单运行文件。使用 Python 3.11 以上在本目录执行 python -B recheck.py 可从原始压缩包独立复算。原始存档、注册表及检查点正文不在交付目录。采集脚本记录本机路径，复测应使用新目录、独立公司标识和新标签。
