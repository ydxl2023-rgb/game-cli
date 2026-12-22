> 2026-12-22 起使用 [SQLite 隔离与采样说明](../save-db/README.md)。下文记录旧版 PlayerPrefs 采样，不再适合作为当前运行步骤。

# Miniwow 村庄事务性能复验

2026-12-14，基线为 1464eb3c。目标是主城移动、装备动作和多英雄交付。只修改数据读写路径，不改变寻路、动画、计时器频率、物品价格、交易时间、结算条件或画质。

## 如何复测

Windows 编辑器 2022.3.61f1，i5-14600KF，RTX 3050，约 64 GB，Game View 1080×1920，目标 60 FPS。使用项目现有 UnityCLI、装备验收观察器及 Game View 录制。计时轮不录屏。原始帧位于 client/Library/MWPerf，业务证据在其 runs 子目录。原档、观察器二进制、逐帧日志和录像仅留在忽略区。这里的目录相对于 miniwow。

先独占已打开的 client 编辑器，停止播放，确认三个原始键存在，无 perf.* 冲突。用 pwsh 7 从 client 执行下列命令。全新的采样目录才建立注册表备份，已有备份不可覆盖。工具仅用于该项目 Windows Editor。有项目脚本变动时先检查插桩匹配，禁止把临时探针带入产品。

~~~powershell
$u = './Library/UnityCLI/UnityCLI.exe'
& $u ping
& $u run status
New-Item -ItemType Directory -Path Library/MWPerf -ErrorAction Stop
reg.exe export 'HKCU\Software\Unity\UnityEditor\GameCLI\Miniwow' Library/MWPerf/original.reg
python ../tools/performance/verify_prefs.py
python ../tools/performance/instrument.py add
& $u compile --wait
& $u console --type error --count 100
~~~

确认编译成功、Console 无错误。标签每轮唯一。先跑装备业务，脚本校验源档、制作隔离副本并通过现有保护流程在测试期间切换 PlayerPrefs，退出时回写并核对完整命名空间和类型。主城轮使用 perf.* 独立键，读取当前真实档副本；不要同时使用两种隔离。采样完成确认已停止播放再移除插桩。

~~~powershell
python -X utf8 ../tools/performance/forge.py rerun --build --execute --battle
& ../tools/performance/sample.ps1 rerun -Production
& $u run status
python ../tools/performance/check.py rerun
python ../tools/performance/verify_prefs.py
python ../tools/performance/summary.py rerun
python ../tools/performance/instrument.py remove
Remove-Item -LiteralPath Library/MWPerf/isolated
& $u compile --wait
& $u console --type error --count 100
~~~

check.py 也可传入 runs 下完整的时间戳目录名，复核战报、提交收据、领奖和动画。移除插桩后使用独立标签加 --video 做动态复验。异常退出先检查 runs 的 restoration.json、Unity 状态和历史工具的备份锁，核实副本与真实进度再处理，禁止清档或直接导入旧注册表覆盖后续进度。

## 统计口径

- 用 Canvas.preWillRenderCanvases 每个 Unity 帧只记一次 Stopwatch 间隔。FPS 为帧数除以实测秒数，分位数采用最近秩，长帧严格大于阈值。trace 含调用栈开销，只做归因。早期 before 轮编辑器等待较高，Mono 线程分配计数无效，未混用。
- metrics.csv 的 main、loop、camera、canvas 为 ProfilerRecorder 最近一个 Main Thread、PlayerLoop、Camera.Render、Canvas.BuildBatch 标记样本的均值，单位 ms。编辑器子循环可能缺样，不能当完整主线程时间线，也不能相减得出渲染耗时。Render Thread 返回零，不能推断 GPU 空闲。allocKiB 为 GC Allocated In Frame 的每帧均值，gc 为 GC.CollectionCount(0) 增量。起止及峰值是 GC.GetTotalMemory(false) 托管内存 MiB，包括编辑器干扰，不代表进程峰值。
- requests / writes 对应村庄 Commit 中发起及实际完成的 PlayerPrefs.SetString + Save 调用，不包括任务和开场，也不代表硬件写次数。serialize / write / copy / deserialize 分别是每次提交序列化、设置与保存、完整快照往返及其反序列化平均毫秒。activityMs 为剥离历史战报的投影往返均值。dispatchMs 统计原派遣深拷贝或新路线快照。空值表示没有该操作。minChars / maxChars 是提交 JSON 的字符数，Windows Editor 使用注册表而非独立存档文件。
- 主城轮静置、走动、90 秒连续采样沿用同一副本。走动由 HomeRuntime.SetPlayerInput 驱动，逐帧记录玩家位置；业务轮经点击与原摇杆导航。生产轮在同一来源副本上启用医院、旅馆自动生产，观察计时和产出后暂停、恢复、停止并重进。基线生产单独进入，最终轮接续主城采样，开工前余额和工作状态另核对。
- 业务输入来自 original-legal-start，副本增加两种材料、玩家及英雄金币。两轮相同初始村庄 JSON，实际随机战报、时钟、角色到达帧和操作耗时会变化。制造包含确认、收据检查、关闭结果及再次选择，单独的进度窗口以原 ForgeFrames 的可见状态为准。计时包含必要 CLI 调用和战斗结算截图，未裁掉慢帧。
