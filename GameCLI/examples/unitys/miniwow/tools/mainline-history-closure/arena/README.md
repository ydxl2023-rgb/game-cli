# 竞技场独立进程恢复通过

本项只补 Unity Editor 进程中断。复用 [MW-053 R2 guide 原片与核对](../../mainline-preflight-mw053/REVIEW.md) 和 [历史竞技场复核](../../arena-system/FINAL-REVIEW.md)。JointArena-R2-guide/20261218-083405-db1d0946 的 snapshot-submitted.json 为辅助分支胜场已结算、结果未确认的原件。没有新开战斗、调整存档字段或改变时间。该场不计入自然主线。

## 结果

2026-12-18 17:04:05～17:06:27，141.69 秒。三次独立启动均由 App.unity 正常登录。见 [证据摘要](evidence.json)，日志、原始快照和进程记录保存在本机 D:\ArenaRecovery_20261218_1654。内部 events.txt 用 UTC，process.txt 用本地时间。

- PID 2400 从隔离存储读出的三键与源文件逐字节相等。正常进入未确认战报，17:05:32 检测十个战斗角色和 Speed、Skip 时终止该 PID。此时参与 1，pending 1，revision 2。
- PID 104272 启动时与终止前完整三键同为 f378babe4255ff8f8b60e577cff539de227d9a85b4be997d2df88dc8362362d2。重新打开同场，实点 Skip、ResultExit、HistoryExit、RankExit，pending 0，revision 3。完整竞技场对象与历史 acknowledged 相等。
- PID 88056 正常重开到 Home，未再次弹战报。前次 home 采样至本次启动仅 hospital、idle、recovery 有退出时差异。七个快照的战报、积分 1030、排名 443、票 9、代币 30、190003 ×6、钻石 2698、参与 1、完整任务列表及 94 张任务收据相同。61502 仍为 1 且待领。两次正常退出码均为 0。

## 隔离和复核

独立复制当前 Assets、Packages、LocalPackages、ProjectSettings 及部分 Library 缓存，排除 GameCLIProject.json，使用唯一公司名 ArenaRecovery_20261218_1654 和产品名 IsolatedTest。compare.py 对比全部 Assets/Scripts C#、Assets 下 bytes、两个场景、MiniwowChapterProbe 与 UISystem，1082 项一致。清单摘要 c6b03e0790f6e04d804dac5b8f0e76871c98491f3cb0173c98270e6fe18d964b。

初次 run.ps1 interrupt 用 ArenaRecoveryBatch.cs.txt，PID 95816 于 16:56:42～17:03:48 完成副本首次导入和写入一次未编辑原件。batchmode 在 Play 4775 帧仍无按钮，80 秒超时退出 2，保留 batch-* 文件。目标 XApp、XRes 等有 WaitForEndOfFrame 依赖。换用 private.py interrupt resume verify 在未切换前台的独立 Windows Desktop 启动同副本，使用 ArenaRecoveryProbe.cs.txt 仅读既有存储。各次按独立管道 PID 及副本路径核对后调用 MiniwowHomeProbe.SetResolution(1080,1920)，回执 size-*.txt。校验方式为在本目录执行 python -B check.py D:\ArenaRecovery_20261218_1654。未操作共享 Unity 或个人存储。

参考 development 的 SystemScenarioProbe.LoginReady 通过 UISystem.TryGetWidget 判断页面，目标包同名重载从现有页面逆序查询。测试沿用 MiniwowChapterProbe.ClickButton 的真实射线和点击处理，CapturePreferences 读三键。产品 ArenaSystem 在 Home 会话有 pending 时打开页面，UIArena 选中同编号战报播放，结果和排名奖励关闭后走 FinishArena 校验 ID，提交一次清除 pending。源码漂移检查 stale，未改基线或产品实现。测试探针仅编译于临时工程。

本次签进程和账本，无新增画面签收。初次战斗与画面沿用历史原件。未验证发布包、支付落盘中断、真实日周跨期或末章独立任务。MW-042 保持 blocked。

17:07 确认四个测试 PID 均退出，清理唯一测试公司名下刚生成的 IsolatedTest 七键及空父项。测试副本及原始证据留本机供独立回查。
