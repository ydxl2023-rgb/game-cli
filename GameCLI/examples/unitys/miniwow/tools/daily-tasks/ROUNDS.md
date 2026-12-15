# MW-037 唯一轮次台账

开工 HEAD 为 3b4ba6ef3d14dd3a8ef8c967d4b2bfcba9b71cc1。数据库原状态 planned，无同单历史运行记录。上限 3 轮。MW-054 已用完 3 轮，MW-076 封存。不改两账。证据相对 client/Library/GameCLI/MW037。

## 开发预检

20261214-150733-preflight 用时 123.26 秒。第十章真实领取触发功能提示及自动首充页，手动首充页实发 OpenSystem(4)，重启恢复。异常退出路径封片。每日入口在前后和重启时均为 Invalid，未派日常实例。该档仅作受影响接口预检。restoration.json 双镜像逐值及哈希一致，Unity 停止未暂停。导表初次缺 .NET 8 运行时，改用进程级 Major 跨主版本运行。静检第一次输出路径解析错误、初次代码规范检查未通过，已修正。首次导入验收脚本发现 preflight 同名冲突，开跑前改为 mw037_preflight。

## R1

候选索引 freeze-R1.json。范围为冻结候选代码、配置、原生资产、跨系统接口和合法可达档。第 13、14 章自然链不可执行。主 Agent 独占 Unity，独立验收者只读核对。

20261214-151235-R1 实跑 83.30 秒。第 10 章旧档仅核锁定拒绝、首充手动/自动对照、四档高度、模拟安全区和按钮命中。shared-window-video/capture.mp4 为 313 帧，shared-pts.json 给出四个实点。预检另有 unlock 和 manual 两段 354 帧。两次独立保护均见各自 protection.json、typed-backup.json、typed-restored.json、restoration.json、final-editor.json、final-console.json。控制异常和正常出口均封片。两次完整命名空间哈希相同，均无活动备份、录制、暂停或播放。

产品未通过项见 INDEPENDENT.md。正式工具未失败。业务未验与动态缺证见 DELIVERY.md。R1 预制记录留在 author-R1，运行与媒体未覆盖开放态。

## R2 集中修复和差异复验

R1 冻结 15:12:21 UTC，R2 冻结 15:20:05 UTC。freeze-R2.json 共 1329 项，含共享奖励预制及复用图。SHA256 为 f9376bbbe6468ae7263cf53d23926724a83cf2bae589e9bd6a3a3c6e923734f6。新增 21 项原图核对、共享箭头定位、集市窗口顺序、已领样式和关闭隔离，修复公开日常集合、进度同键变化及查看就绪。Home、Task、DailyTask 与 architecture 的 repair 报告通过，Master、Recruit 未再修改，复用 audit 通过结果。编译见 compile-repair.json，Console 见 console-repair.json、console-applied.json，原生绑定分别 5/5 和 8/8。既有 review 提示保留在各报告。

只复核变更和缺证，未开 Play、未执行写档。锁定分支不重复实跑；R1 观察只证明 R1。无日常原片、跨期或第 14 章业务证据。最多三轮，本账已占两轮，同一阻断不再重复启动。不得重置或另立台账。

## R3 最终差异复验

R3 冻结 15:22:46 UTC，最终 Unity 检查 15:23:18 UTC。R1 冻结到最终检查累计 10 分 57 秒，含集中修复和间隔，R2、R3 的 Play 时间均为零。仅 DailyTaskSystem.cs 变化。freeze-R3.json 的 SHA256 为 38211970a4d515890337ae9e2c477c4e76a8d93c4b1206d26b0983a38e0f2f93。可见时同一数组按奖励层、日常页顺序关闭，未显示时仅取消日常加载。无真实目的地时在关闭前拒绝。DailyTask-final.json、architecture-final.json、compile-final.json、console-final.json 均通过。editor-final.json 确认停止未暂停，verified-final.log 复核原档与 1329 项指纹，无活动保护或录制进程。

独立静态差异已核。已有 3/3 轮，停止本单，不追加或重置。功能、动态及持久化缺证继续阻断，执行状态 blocked。后续联验前须有用户提供的同版本宝箱原件、合法自然开放链和真实消费者；任何后续验收安排不得以改名或重建台账规避本次上限。
2026-12-14 23:23:47 北京时间仅更新 MW-037，readback.json 回读 blocked 及 8 个存在的证据路径。db-check-final.json 共 78 单，缺失、定义变化、悬挂依赖均为空。
