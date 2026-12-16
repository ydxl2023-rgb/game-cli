# MW-042 第三轮证据补充

2026-12-16，UTC+8。唯一台账见 [ROUNDS.md](ROUNDS.md)。R1、R2 的原表、资源、离线胜负和规则检查复用。原 R2 之后用户批准接通章节与调整本机测试档，见 [ACCESS.md](ACCESS.md)。本轮复验新接通和此前未验部分。

## 操作与证据

目录相对 client/Library/GameCLI。Editor 开始时处于 Play。初次正常返回期间 Editor 停止，保护脚本的运行态复查未完成。未在该状态下切档。停机重新捕获 HospitalSystem/20261216-083712Z-current-user-protected，核对保护归档、类型化档及完整命名空间的双镜像后才执行。以此为真实恢复基准。清理需求在副本处理，当前账号原有一条已结算战报。

候选 [R3](candidates/R3.json) 基于 8bd92d64，覆盖 check.py 和 final_review.py。通过 check.py build-rows ArenaLast 在外部程序集加入控件数组定位，保留原指针稳定性、顶层射线和录制检查。入口为 final_review.py --execute-frozen-R3。每组用预置输入哈希，独立保护与还原。输出仅在本机，禁止将这里的个人档当成可跨机器分发的夹具。ArenaSystem/R3.log 汇总三组。各目录内 actions.jsonl 是派发记录，snapshot-*.json 是实收账本，outcomes.json 只判脚本断言。recordings-000001/video-index.json 对应原片 capture.mp4。restoration.json、final-console.json、final-editor.json 和 duration.json 记录各组收尾。

## 实点

- Continuous/arena-R3-guide/20261216-084047-718af2b9，40.89 秒。授权测试档首战前状态。按 61502 跳转，十个原路径全部派发，含第 5 张英雄和最终挑战。生成首份有效战报后 pending=1，退出至登录后完整 Stop/Play，恢复同一场，切换倍速、跳过、关结果后 pending=0。票数 0、代币 20、190003 共 4 个，排名 534、998 分，参与 1 次，任务待领取，归档逐项未变。覆盖正常关闭会话后重入，不代表强杀进程。
- Continuous/arena-R3-account/20261216-084128-e8be0d49，61.83 秒。使用本次用户备份副本，在 1080×2400 模拟安全区操作。战报统计及回放后完整竞技场数据和相关余额未变。取消兑换后以 20 代币换 1 个 83008，代币 30→10，物品 20→21。防守保存 139 后编辑清空再取消，原阵容保留。无票时发起挑战，查询购买并取消，随后实购 1 张，钻石 420→370，刷新五席后 360，原五位不再出现。进入战前后取消，票数 1。切换日周预览并完整重启，账本一致。加量后主动取消，不能算余额不足提交实测。
- Continuous/arena-R3-chapter/20261216-084230-c0185392，122.80 秒。使用 Continuous/assisted/20261215-071941-fedb64a9/checkpoints/00028.json，SHA256 7a9214fa6cc40025a398cc1b8d2a3e0db4d12cbab37d045a4a3e4f05bd43a2cf。该档前期获得过资源辅助，有 96 项真实已领记录，不作全程自然通关结论。读档自动从 14 进入 15。签到和首充仅正常关闭。导航对话完成时未解锁，实领 61501 同时开放竞技场和试炼，凭证 1。十步实点后五人胜，首胜达 1030 分、第 443 名。30 代币、190003×6，首跨历史奖 58 钻。再领 61502，另得金币和代币各 10，未派发后三项。

## 未通过与后续决策

1. 战斗记录中同一败场，records.png、replay-result.png、持久记录和 -2 分一致，stats.png 却将左侧我方标为胜方。原 UIPvPArenaStatisticView.OnShow 依据 winCtrl 切换背景、双方胜负与进度条颜色。UIArena.Statistics 只更新数值，MiniwowArenaSetup.Stats 未绑定胜负状态。需按同一冻结战报在两种入口同步显示，检查双方颜色及详情页切换。
2. 无票挑战后立即打开购买，buy-prompt.png 的“挑战次数不足”浮条与购券文字相叠。需核 UIArena.Purchase 与 ArenaNotice 的存续时序，窗口开启后保持信息可读。
3. ApplySafeArea 在 UIArena 创建之前运行。长屏操作和主城安全区有实证，内页创建后没有确认模拟内边距，不能宣称内页安全区通过。单张截图出现的边缘截取以原片为准。胜场原片有约 11.61 秒采样间隙，缺失期间无法判定画面连续性。
4. 跨日、跨周仅有隔离断言，日周界面是预览。未调整时钟，未实测真实日周边界或独立包强杀。后续章节的任务沿用隔离检查，未提前开放。

## 收尾

三组受保护实跑共 225.52 秒，共 82 次指针派发。每组确认备份六份文件哈希，逐值恢复 exactNamespace、exactTyped，命名空间 SHA256 a1f08b461edc251a1fd0737fb962c0f2aaa48c3140018374f801924961d4c3cc。终态再次逐值核原始用户存储，1 场、998 分、30 代币、420 钻。无活动测试备份。ArenaSystem/compile12.json、errors12.json、R3-status.json、R3-console.json 及三组 final-console.json 记录编译、停止未暂停和零错误。R3-code.json 仍为 failed，4 项既有错误。R3-architecture.json 为 incomplete，9 项既有条件编译问题。

独立复核见 [业务与账本](independent/R3.md)和[媒体](independent/media-R3.md)。脚本断言通过，系统验收未通过。按工作流第 3 轮达到上限后安全收尾，不改动冻结产品或追加轮次。待用户决定是否另行授权修复与复验。
