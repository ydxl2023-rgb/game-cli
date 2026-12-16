# 2026-12-16 追加授权与测试入口

用户在 R2 结束后确认基础玩法与对应章节任务同步开放、同步验收，并授权调整自己的本机存档。本节更新早前“14 章止点、等 MW-055 开放”的结论。原候选记录保留。本次是入口接通和指定存档的专项验证，未追加整体验收或清零已有轮次。

## 入口与表

propTask.TaskChapter 的第 14 章 NextChapterID 调为 15。TaskSystem.InstallTasks 和 TaskCollectionEntity.AdvanceCompletedChapter 会在旧档重入和全领奖时检查后继。第 15 章本次只派发原顺序前两项，后继为 0。61506、61507、61505 仍有定义，不派发。今后延长时从 tbchaptertask 恢复下一段，校验旧档 RestoreSnapshot 对缺项创建实例并保留已领取项。未在自然通关第 14 章的用户档上验证章界。

61501 对应 tbtask 的 1000040 → Navigate(60021)，RecruitEntity.FindStep 根据当前任务和同一兄弟上次对话 60321 已领选择。新增 propRecruit.RecruitStep 与 RecruitDialogue，保留 tbconversation 3049001 的角色、内容、方向和既有原立绘。对话完成后手领 70041×1。61502 通过现有 1025003 引导和累计参与观察，战败可完成。两个章节校验器明确检查当前止点和原始五项顺序，招募校验器核原文与引用。导表证据在 client/Library/GameCLI/ArenaSystem/access-export2.log、compile11.json、errors11.json。

## 本机存档与实点

以下路径相对 client/Library/GameCLI。个人档原为第 5 章。仅本次授权将章节切到 15，在副本中派发这两项。未补造中间章节收据，未发中间奖励。原有未完成任务仍保留。该档供专项体验，后续从第 5 章正常继续时要使用原档备份。

- 原档双镜像见 HospitalSystem/20261216-081503Z-current-user-protected/protection.json，调整后见 HospitalSystem/20261216-082252Z-current-user-protected/protection.json。各有 protection-mirror 对应目录。敏感存档不进仓库。
- Continuous/arena-access/20261216-081835-a2c1cd4e 中导航已自动开启对话，额外找兄弟气泡未派发。改为等待已有对话。20261216-081917-80271f5f 实点导航 → 雷恩对话 → 领奖 → 功能解锁 → 完整重启 → 试炼 → 进入 → 挑战。见 conversation、unlock、trial、rank、opponents 的 PNG 与 actions.jsonl。
- Continuous/arena-participation/20261216-082113-92c972f7 使用待交付存档副本。实点 15-2 跳转、试炼、竞技场、挑战、末位、前四张英雄卡后手动出战。第 5 张可见，未点击，未将十步全部判通过。首败 998 分第 534 名，20 代币和 4 件 190003，累计 1。手领 61502 后代币再增 10，未派发后续三项。见 prepare、team、combat、result、participation 的 PNG。原片均在各次 recordings-000001/video-index.json。三次隔离运行均精确恢复。
- 最终将原始用户档与真实领取所需的最少字段合并，仅改任务集合、村庄中的对话完成记录、领取收据、70041 和初始竞技场状态。用户余额、英雄、装备及其余字段逐值保持原样。首次登录等待遇到 Unity 域切换，原生命名空间未变，随后等待就绪，通过 Login 的 RestoreUser 安装、停机核对，再做双镜像。见 ArenaSystem/install2.log。交付时 61502 待参与，凭证 1、参与 0、1000 分、未上榜。副本实战没有扣用户凭证。
- 尚待完整自然章界及其他未覆盖项，含胜利、兑换、回放、中断恢复、跨日周结与后续条件。长期原则见 tools/development-tasks/DEVELOPMENT-WORKFLOW.md。
