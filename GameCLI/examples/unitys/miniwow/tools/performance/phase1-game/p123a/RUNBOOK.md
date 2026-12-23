# Miniwow 第一阶段执行记录

本批 p123a 使用 2026-12-23 现场 main 的 af6b07b931a601c37084d35afcac13671a961737 加未提交文件。start.txt 记录原状态。projectstart.json 覆盖实际 20620 个文件，含未跟踪包检查器，maintenancestart.json 覆盖维护端 725 项。漂移 560 项中的 205 项，未更新共享学习索引。

## 范围和责任

主操作者独占隔离构建、队列、测量和集成。分包、UI、NPC 与属性、任务、服务各由专门开发者先查来源，依次集成 A1 至 A6。以已编译文件和单独运行目录固定每批。验收单独只读检查源码、运行数据及视频。本次不修改任何框架源码、存储合同或导表器。

- development 的 GamePlugin.Update 先执行 RPC、实体更新再调用基类。Miniwow 无上述 RPC，沿用基类之后运行中的实体调度。保留 ReadConfigFiles、cfgBundle 与 LoadConfigBundleAsync。XRes.LoadBundleAsync 经 XBundleCoroutine.Run，在 XBundleManager 闲置释放时只有无依赖者的包可卸载，卸载后才解除依赖登记。未改动时钟、等待和缓存。构建走 BundleBuilderEditorUtility.BuildBundles(BuildInfo)，保留直接图检查和发布前失败。
- XEntityManager.QueryEntity<T>、XPluginUtility.FireEvent/PostEvent 和 Widget 绑定都使用冻结包的现有入口。即时通知与延后处理保持原时点。具体方法、输入来源与产品差异见 A1、A2、NPC、A5、A6 各自记录。
- 工程 D:/mwp123a/client，公司 MWPhase123a。原始版本先全文件校验，之后只在隔离副本修改公司、强制选库及探针。非开发 Mono x64，1080×1920，质量 5，垂直同步 1。Editor PID 73852 不参与。启动核验 app.info、boot.config、Mono 目录，拒绝 PlayerConnection。检查点由 save_db.py stage 带外部哈希导入 C:/MWP123a/独立标签。个人偏好和数据库不进入交付。
- 正常包使用发行 Bee 响应文件，仅重编译 Game 程序集，框架和资源复用 A1。M 前缀诊断在独立二进制加载 Mono 回调，任务计数仅在诊断副本。V 前缀为独立画面取证，按真实 Player 帧末采集并串流编码，视频帧序号与实际墙钟见 pts.tsv。测量不含录屏。长帧工具另在外部生成源码副本计时，不写 LocalPackages。
- 未恢复旧测试目录中的任何库。预检失败及诊断异常保留原件。首个后台 gdigrab 录制在窗口尺寸变化时中止，补录抓到桌面遮挡，film1 两段均排除。该轮主进程按预定步骤自然退出，补做库检查。原失败构建退出时留下的孤立锁在验证进程已退出并取得独占文件句柄后移至原构建证据目录。

## 收尾与复核路径

本批实际差异见 [补丁](game.patch) 和 [99 项清单](changes.csv)。对开工实际字节生成，包括之前有本地改动的文件。以 client 为相对根执行 git apply --no-index --check --reverse 通过。git diff --check 对 99 项返回 0。两次 SHA-256 清单均覆盖 20,620 项，除清单所列外无差异。产品包 859 项和维护包 725 项各自前后完全一致，隔离包与产品包一致。历史源码学习索引没有重置。

无需打开 Unity 或接触存档即可从批次目录执行以下命令。使用 Python 3.11 以上标准库。输出依次为 FPS、P50、P95、P99、最大值、超过 50/100 ms 计数、GC 次数、诊断主线程分配。只读核对压缩包散列、CRC、隔离检查、候选文件及连续帧，从 frames.bin 重新计算 [配对](PAIRS.md) 和 [长测](BASELINE-A.md) 主要指标。

~~~pwsh
python -B verify_delivery.py
~~~

需要重新采集时使用新批次、新工程路径、新公司名和全新存档标签。保留工程身份，先按项目 save-db 规则核验双备份与外部散列，按目标批次更新固定路径和公司校验。脚本保留本次现场绝对路径、进程号及输出名，不能照搬旧队列覆盖证据。构建使用 freeze.py、prepare.py、build.ps1、AuditBuild.cs 及 A1 生成器。原失败构建采用替换前的入口，见 first.ps1。后续按批次源码分别运行 stage.py，诊断用 diagnose.py，使用 run.py 独立标签和配套 TSV。隔离库只经已校验的 stage 导入。A1 和 A6 的额外建筑检查用 build_service.py 重新编译仅增加按钮检查的 B1 与 B6，比较功能，排除性能测量。测试运行由一名操作者串行执行。

- 运行依赖包括 Python 的 psutil、numpy、pandas 与本地 Unity 2022.3.61f1 的 Bee 和 Roslyn。复算配对先核对 [普通组](matched0.json) 和 [诊断组](matched1.json) 的步骤哈希、弹窗、焦点和缓存，按 [窗口定义](summary.py) 统计。match.py 可能启动补测，离线检查请使用 verify_delivery.py。
- 长测只在独立目录执行 long/build.py，按 soak.ps1 的先后顺序运行 long/record.py 的 cross、town 模式。使用 long/analyze.py、segments.py、trend.py 核对逐帧、命令和分钟趋势。使用 A2/ownership.py 核对标签目录、轮数和新的空输出目录，存在净增长时返回 1。
- [原失败日志摘录](A1/original-checker.log) 和 [通过摘录](A1/A1-checker.log) 以原始行号定位。原 Editor 构建日志含本机环境，完整文件保存在本机 D:/mwp123a/original/log.txt 和 D:/mwp123a/A1/log.txt，指纹见 [builds.csv](builds.csv)。发行 Player 的日志与采样见 [raw](raw/)，安全清单不包括数据库、注册表或桌面录屏。
