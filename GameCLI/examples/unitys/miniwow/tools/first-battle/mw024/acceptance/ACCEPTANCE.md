# MW-024 首关独立验收

2026-11-30。独立验收结论 **passed**。目标为 Miniwow 客户端首关 101001、任务 60111，Unity 2022.3.61f1 Editor Play Mode，本地规则 v2、新战报格式 2。受验代码、预制、Excel 和独立探针 SHA-256 见 [version.json](version.json)。基线提交为 9c353c1，复验针对其后工作区改动。

| 验收项 | 结果 | 输入、观测和原始证据 |
| --- | --- | --- |
| 选关、集结、三路开战 | passed | 两档均经主城入口、StageClick、SelectClick、GatherClick 射线点击。初次开战采样 3 个房间与 3 个战斗相机，金 19000、无通关、无场次收据。[满血原始输出](healthy.jsonl) · [弱队原始输出](weak.jsonl) |
| 冻结阵容、实际模型和归属 | passed | 将 129/89、125/71、133/100 分配给三路，反转入参数组并释放源 roster；本场仍显示 hero_20029、hero_20025、hero_20033，英雄实例 2、1、3，各路最后生命 54、29、44。同一初始输入的交战、回合、动作、效果序列相等。缺员、未拥有、重复、治疗中四组请求均被拒绝。[阵容及实际运行对象](load.jsonl) · [资格和确定性](healthy.jsonl) |
| 有序效果、跨房间与长动作 | passed | 对第一路第一击注入群伤 −3/−4，再对首目标治疗 +2。最终两条血条分别为开场生命 −1/−4。暂停推动 Spine 轨道、单独推进房间时钟 10 秒，动作游标保持；恢复后两倍速均可结束。正常和倍速分别耗时 486 和 251 个 25ms 采样步，三次交战、17 次动作的游标、逐目标生命、上限序列相同。将实时配置首怪生命从 20 改为 1019 后重播相同序列化战报，首怪上限仍为 20，测试后还原配置。[Replay 输入和逐动作真实血条](healthy.jsonl) |
| v2 胜负和提交时点 | passed | 125、129、133 满血时胜 3/3，卡片生命 65、58、44。15、40、100 时胜 1/3，卡片生命 0、0、44。持续读取真实 PlayerPrefs，开场至最后一路结束前交易为空，胜利提交后已有通关且仍为 19000。失败回城可重新选关并完成另一场失败，仍未通关。[战斗画面](battle.png) · [胜利](victory.png) · [弱队战斗](weakened.png) · [失败](loss.png) |
| 回城、手领与重登 | passed | 场景与房间退出回到 0，战斗相机清空，原有两台主相机恢复，Home 就绪。主城任务栏可点击，金币 19000→19400；重复领取和重登再发领取请求仍为 19400。弱队持续为 19000。验证期间主城 ActorShape 总数随城镇逻辑在 8–9 之间变化，战斗模型属于房间场景并随场景卸载。[满血](healthy.jsonl) · [弱队](weak.jsonl) |
| A/B/A、旧档 | passed | 满血及弱队档各提交 A 和 B，从事件及实体提交两条路径重发旧 A，实体拒绝，最近战报仍为 B，只有两条场次收据，重登保持 B。旧档使用改造前捕获的平铺 actions 胜利战报，保留首通及已领收据，金币 19400，重登并再次领取仍为 19400。原玩家三个存储键的存在性和值指纹在 Restore 后逐项相同。[旧档原始战报](legacy-report.json) · [旧档复验](legacy.jsonl) |
| 加载失败和快速重进 | passed | 对当前加载主动返回空 Widget；另将第二路模型键换为不存在的 int.MaxValue，复现创建首房间后的真实加载异常。故障场次无战报/进度增量，旧 Runtime 已销毁，房间与相机恢复。让 A 在 Load 状态关闭并同帧启动 B，随后注入 A 的 OnOpened(null)、FightFinished、FightClosed，B 仍能建三路、完成播放和提交。[故障原始输出](load.jsonl) · [注入错误堆栈](injected-console.json) |
| 构建与架构 | passed | 独立编译及正常会话 Console 错误数 0。代码检查覆盖 11 个文件，242 个成员，架构检查 134 个文件、11 个系统，无依赖问题；静态工具的检测边界见原始报告。[编译](compile.jsonl) · [最终 Console](final-console.json) · [代码检查](code.json) · [架构检查](architecture.json) |
| 技能和 Buff 叠层/到期 | not-applicable | 首关 v2 仅使用普攻与反击，作用于多目标的伤害与治疗由合成报文覆盖。|

复验脚本从 Miniwow 根目录执行。复制 legacy-report.json 为 client/Library/MW024-legacy.json，运行 `python tools/first-battle/mw024/acceptance/verify.py compile` 后，用同一命令分别指定 healthy、weak、legacy、load。load 故意引入模型加载异常，日志单独保留。Unity 已退出 Play Mode，玩家存档已恢复。全套基线与受验版本均在同一独立工程。

验收使用 development FightRuntime 的状态机推进、目标 UISystem 的 CloseWidget/取消加载和 RuntimeManager.DestroyWhenStopped 的退出机制核对产品差异。首关离线计算和固定三路房间使用产品配置。参考源码漂移原始结果见 [drift.json](drift.json)。[独立探针](../../../../client/Assets/Editor/MW024IndependentProbe.cs)

初次截图的 UnityCLI 输出命中了缓存启动画面。交付的四张图由 Game View 在 WaitForEndOfFrame 后采集，逐张查看并复核了卡片和三路画面。先前包含 CLI 截图失败和临时主城角色数量断言的运行记录分别留在 initial-screen-path.jsonl、healthy-flow.jsonl、weak-initial.jsonl。
