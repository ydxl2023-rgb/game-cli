# 编辑器与 Player 的测量边界

## 为什么出现 11 和 60 FPS

旧 FrameRun 由 EditorApplication.update 驱动，按 Time.frameCount 去重后用墙钟差取帧间隔。没有新游戏帧时，等待也算在内。旧 171856 进程普通窗口 69 帧只有 11.247 FPS，分布为 30 帧短于 10 ms，18 帧约 100 ms，21 帧约 200 ms。启动未登录已出现节拍。进程整体 Application.Idle 61.47 秒、64.1%，FrameRun.Tick 合计仅 167 ms。旧 172416 则有 360 帧、59.998 FPS，无相同 Idle 统计行；173950 也有 59.998 FPS，Idle 仅 3.2%。这些是进程级统计，不能逐帧扣除。详见 [历史对照](framework/README.md)。

目前最有支持的解释是慢组存在大量 Editor 空闲等待或更新调度受限。隐藏启动、Game View 选择、Windows 前台、节能和采样工具状态是不同变量。快慢组都有隐藏启动，旧记录没有足够信息确定唯一开关。不能宣称 SQLite 升级就能把 11 提到 60。普通包 soak113 在 Application.isFocused 真、假两组分别约 59.978、59.999 FPS。该测试为失焦采样开启 runInBackground，产品序列化默认关闭。不能外推到最小化或默认后台状态。

## 本轮控制条件

Unity 2022.3.61f1。保留原会话，只对独立公司和独立目录的副本操作。App 场景，当前产品编辑器资源来源，Windows 目标。屏幕 60 Hz，平衡电源，未改驱动策略或其他进程。明确区分系统前台 PID、编辑器内部选中窗口、Application.isFocused 和渲染计数。编辑器会额外执行 Scene View 绘制、包与资源数据库、Inspector 和后台更新。Profiler.enabled 切换仅测编辑器内置采集开关，未挂外部 Profiler，不含 Deep Profile。

首次 editor113 抓到 edit.snap，未进入 Play，关闭了本次独立进程。原因未确认。改成在 EditorApplication.update 等待刷新完成再申请 Play，第二次 editorPlay 成功进场。两轮分别保留，前一轮不作为 Play 游戏样本。Editor 日志还包含更新服务、localhost 连接失败等环境噪声，不能将其时间自动归给游戏。正式对照以第二轮为准。

## 实测结果

[每步条件与计数](core/data/editorPlay/conditions.csv) · [原始动作](core/data/editorPlay/actions.csv) · [编辑态](framework/snap/editorPairedEdit/summary.json) · [Play](framework/snap/editorPlay/summary.json) · [分类和引用分析](framework/snap/README.md)

editorPlay 进程 PID 14616。1080×1920，6,190 帧连续。启动时 Profiler 关闭。命令在采样点之后执行，下表用下一命令前的窗口与状态核实。系统采样没有命中此进程在前台，因此覆盖的是 Editor 内部焦点变化。Draw 计数稀疏，Scene 和部分 Game 窗口为零，不能拿这个进程验证真实 GPU 负载。

|步骤|窗口与 Profiler|update 次数 / 游戏帧|FPS|P95 / 最大 ms|Recorder B/帧|托管已用峰值 MiB|
|---|---|---:|---:|---:|---:|---:|
|14|Game 关|7730 / 888|59.17|20.61 / 55.02|80160|988.50|
|15|Scene 关|4850 / 892|59.42|20.28 / 151.11|75353|991.77|
|16|Game 关|7610 / 858|57.18|23.10 / 110.45|88282|996.89|
|17|Game 开|4383 / 678|56.47|26.62 / 118.10|108079|1011.53|
|18|Game 关|6317 / 718|59.79|19.92 / 47.03|68647|785.70|

切到 Scene 时 isFocused 均值变为 0，回到 Game 为 1，未重现 11 FPS。Profiler 开启时 P95 较前后窗口高，单次串行有回收与预热差异，不推导固定百分比。Editor 更新频率远高于游戏帧数。Game View 选中不代表每次都渲染，Editor Recorder 也不用于替代 Windows Player 的分配。进程工作集峰值 2766.96 MiB、私有提交峰值 3617.54 MiB。#4 启动 1315.93 ms、#293 登录 1654.44 ms、#5552 快照 1370.55 ms。最后一项为工具干扰。

## 历史 800–1100 MiB 的解释

同进程进入 Play 前 GC Used 614875136 B，约 586.39 MiB，Reserved 727937024 B。第一批仅编辑态读数约 611.67 MiB，支持基线自身存在波动。进入登录检查时约 750.35 MiB，进入游戏窗口峰值约 978.01 MiB，Profiler 打开阶段最高 **1011.53 MiB**，同段末已回到 698.24 MiB。关闭后保留堆仍在 1026.97 MiB。Play 快照时 GC Used 818782208 B，约 780.85 MiB。高峰与快照时刻不同。

- 两份图分别识别 97444 / 1066141 个托管对象，名义浅大小 8765950 / 85303729 B。后者配置可达 38758420 B，与 Player 相同。Spine 可达 18770652 B，Editor 静态可达 31573239 B，其中 18437604 B 与其他选定根共享。两次均有 185 个未恢复的 GCHandle。未识别的大额空间不属于已归因的活对象，也无法全部认定为垃圾。
- Play 原生对象 19961 个，合计 833416702 B，Texture2D 1187 个、538967292 B。ProfilerUsed 142378352 B、GraphicsUsed 471935450 B。这些独立维度不可填进托管分解中。可确认编辑器基数很大、游戏固定配置和骨骼图显著、临时对象与堆保留放大峰值。不能把进入 Play 前后的读数差直接称作纯游戏常驻。
