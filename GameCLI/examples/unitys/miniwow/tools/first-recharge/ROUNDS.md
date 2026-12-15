# MW-036 首充查看唯一轮次台账

2026-12-14。工作区起点 3b4ba6ef3d14dd3a8ef8c967d4b2bfcba9b71cc1。开工时本单 planned、无历史证据，未找到同范围实跑轮次。上限三轮。MW-054 已阻断并用完三轮，MW-076 基础签收五轮记录封存，不在本账重跑。路径均相对 client/Library/GameCLI/MW036，原始用户镜像仅在本机。

## 交接前

- 约 22:08 至 22:25 研究、原件重取、配置与制作。源码漂移 196 项，详见 drift.json。机器缺 .NET 8 运行时，第一次 e2cs 启动失败。用进程级 DOTNET_ROLL_FORWARD=Major 后两次导出通过，第二次补圣印文字，见 export-final.log。初次原生预演 dry1.json 拒绝未解引用的语言 ID，改查 LanguageConfig 后 dry2.json、page1.json、entry-dry.json、entry.json 通过。未进入 Play。首轮前代码静检修正 OX018、OX019。verify architecture 首次传参有误，复跑 architecture.json 通过。
- 22:25:20 至 22:27:14 专项工具预检 20261214-142520-preflight，114.55 秒。使用 0390 历史专项完整原档，实际章节页领 61194，奖励和解锁页关闭后自动呈现，关闭后手点 104。unlock 原片 251 帧，manual 原片 102 帧。实际点击 stamp 为 Int64，封片保留原始 PTS。受控异常退出 video 后无残留录制。018-initial-closed.json 观测真实参数 4，未派任务不落档。020、021 为 Stop → Play 后状态与持久结果。完整恢复见 restoration.json。发现角色名自适应缺失，按原关系调整，在背景就绪时测量文字，未重做未变预制。
- 22:27 至 22:28 编译及静检复查。compile-final.json、console-final.json、code-final.json、Home-verify.json、Master-verify.json、architecture.json。GamePlugin.cs:359 对空资源返回失败，与配置加载契约一致。Editor 分支由当前 Unity 编译检查，静态分析未覆盖失活分支及完整运行时反射、热更或发布环境。

## R1

- 22:28:57 独立验收者 review 接管。candidate1.json 共 12045 文件，SHA256 833478d73660c2cddd4c7d9ac651d338a4cf327660e95043442d5633cdd2f7ea。执行 review/run.py R1 formal1 --execute。正式证据 20261214-142857-R1。媒体审查独立只读。
- 22:31:37 结束，159.923 秒。[独立功能审查](review/R1.md) 与 [原片复核](review/media-R1.md) 退回。产品失败为反馈层穿透、关闭无响应及相邻日期标题遮挡。未验首技能末行和术语、入场取消、已领奖旧档。工具有切域瞬时错误，自动等待恢复，无本轮终止。任务自然派发未验。三片封片并精确恢复。
- 集中修复至 22:38。价格反馈层由完整根接管射线，专属关闭绑定只撤本层，移除切页撤层。原始页签图与位置保留，标题按未遮挡区定位，选中图接管重叠处射线。重新制作和索引，预演与写入记录 dry-r2.json、apply-r2.json。编译 compile-r2.json、console-r2.json，代码 code-r2.json，架构 architecture-r2.json。R1 未变动的 Home、Master、真实领取、重启及物品类型证据复用。旧检查脚本复制留档 review1，候选复算只能使用各自冻结时版本。

## R2

- 22:38:56 接管，candidate2.json 共 12046 文件，SHA256 eada84238116dc8557688bb4cae45fca077d32f706a9bcde07c675a4b2719bbc。review/run.py R2 formal2b --execute。使用 MW054/20261214-105718-late/0402-claimed-61194-natural-preferences.json 只读输入，SHA256 ea6e56a64ecb90d6d00630376bf438618deffa8127e5116989a5c717d979c5d8。正式目录 20261214-143856-R2。

- 22:40:41 完成，104.843 秒。候选前后相同。[独立检查](review/R2.md) 与 [原片复核](review/media-R2.md)。006～007 真实关闭中断时未就绪且事件为空，009 呈现后的观察仅一次。首日 glow、light、Effect 粒子在录，关闭后只剩场景 Flame、Sparks。三组价格提示各四项底层探测均被挡，专属关闭后页签不变。七天标题可辨。第一技能末行滚动后可读，下缘贴边，详见媒体意见。075 零交互失败，076 关闭回收，077 数据对比。切域瞬时请求错误由既有等待机制恢复。正式两轮累计 264.766 秒。未开第三轮。
- 预检、R1、R2 均 exactTyped、exactNamespace 为 true，哈希分别 1d69c251efa05cb84fa58d982fed1aebd0948b84393502546f62fd0dc66e0f93、dae9e06543a8a7996d12fc23f583c242b635dee682b706b157027b85b28d31ee。22:41:05 再查停止、未暂停、无活动备份与 FFmpeg，Console error 0。

## 原始证据读取方式

每次实跑目录内 unity.jsonl 保留 CLI 参数、时间和结果。编号文件为同轮观测、点击与业务快照。[本机原件、大小与 SHA256](EVIDENCE.csv)。各录制段的 NAME-window-video/capture.mp4 为 start_capture 和 finish_capture 封片原件，NAME-manifest.json、NAME-pts.json、NAME-capture-time.json 分别给出清单、原片时间戳与录制时段。关键帧对照见独立媒体报告。protection.json 索引用户镜像，typed-restored.json、restoration.json、final-console.json、final-editor.json、duration.json 为逐值恢复、哈希、控制台、编辑器终态和耗时。用户全档与原生命名空间留在本机受保护路径，不进交付源。

工单于 22:42:56 更新为 blocked，回读 readback.json 中九个证据路径均存在。db-check-final.json 共 78 单，缺失、定义变化、悬挂依赖均为空。最终 candidate2 复算相同。
