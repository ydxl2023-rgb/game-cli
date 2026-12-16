# MW-044 与 MW-045 共用整体验收

起点 ea27558b34151cb682bf905f378f2ea74ec54db9。两单原为 planned，进度与证据空白。上限三轮。塔 R1、R2 属于 MW-043 与 MW-047，原结论保留。开发起点已用 0 轮。本批共用 3 轮，第三轮通过后停止。用户原有 ART-REPLACEMENT.md 和两份 NEXT 提示保持原样。

## 开发与工具预检

所有实跑目录相对 client/Library/GameCLI/Continuous。每次以当时全档和完整命名空间重新建立双镜像，原始用户键值不入库。首次正常停机镜像 InnSystem/20261216-102517Z-current-user-protected，活跃到停止未变更任何键。保护和还原均使用原连续工具链。

- 编译预检修正 ButtonClick 返回值、RectTransform 取值和返回按钮的 metadata 命名冲突。正式导出日志在 StatueSystem/export.log。
- statue-preflight/20261216-103041-36bee95e 在内存看到 61505，但首次归档未补项。TaskCollectionEntity.Restore 对新增项立即保存。statue-preflight2/20261216-103130-d2c5d53d 重跑通过实际替换、取消、分解、强化、重启和尺寸切换。分解四枚给 208，强化后剩 28。实拍发现标题裁切、属性行遮挡和分解灰态，已集中修正。
- statue-guide-dev/20261216-103549-21844ac0 真实首项引导与装配。statue-chapter-dev/20261216-103649-b9a8db25 从 61506 待领到首层、61507、61505、重启、扫荡、第二层。61505 中断确认用 00010 和 00011 两份连续档在隔离 Mono 复核，经济收据存在时只修复一次。
- 奖励卡片增加预览后，statue-preview-dev/20261216-104342-94b4d5e6 已领取，关闭弹窗时旧探针中心命中奖励卡。改用空白背景，statue-preview2/20261216-104458-223b8421 从真实 61507 待领档接续，复核领前、到账、双解锁、装配、手领、重启及两枚扫荡逐实例预览。上述开发预检均单独封片并核对恢复。
- 最终开发编译 compile9、errors9-finish、ui-dry-run、ui-apply 均在 StatueSystem。Home、Task、Master、Tower、Blacksmith、Statue 原始报告前缀 check-1797417912653-。架构检查与塔基线同为九个 OXA_CONDITIONAL，文件集合相同，均是 UNITY_EDITOR 或 DEVELOPMENT_BUILD，未报告 OXA001。未将 incomplete 记为通过。生产统计核对日志 isolated.log、tower-regression.log、chapter-recovery/result.txt。

## R1

2026-12-16 10:46:21 UTC 冻结 [360 项清单](candidates/R1.json)，SHA-256 ccc67f72a8accbc8f538b62975457ab536697b351f3e3410fd831711f66b41fb。库存与主线为一份候选的两条输入。使用 python -X utf8 -B tools/statue-system/journey.py --observer StatuePreview2New --case statue-R1-inventory --route inventory，再运行同入口 --case statue-R1-chapter --route chapter。观察器由 build.py StatuePreview2 生成。每次校验 source、review 的输入哈希与引擎引用。未做轮内修复。

10:57:17 UTC 封存 R1，耗时 10 分 56 秒，360 项复算一致。独立[业务与代码](independent/R1.md)、[库存审片](independent/R1-inventory.md)、[章节审片](independent/R1-chapter.md)退回。库存 statue-R1-inventory/20261216-104636-96bfe714 与主线 statue-R1-chapter/20261216-104807-4ea1a99b，35 检查点、94 点击、双恢复通过，五段视频。目录均含 actions.jsonl、transactions.jsonl、ledger-index.json、recordings-000001/video-index.json 与 timeline.jsonl、restoration.json、final-console.json。缺陷包括铁匠投影、分解奖励、词条比较、塔奖励预览、扫荡角标、卡片层次与品质色、短屏强化遮挡与底栏。旧战斗核算索引不符，独立重跑数值一致。无本轮运行工具阻断。原始主城活动气泡与入口邻近，未挡住府邸点击，未扩改主城活动。

## 集中修复与预检

- CaptureEquipmentView 复制已装配实例、词条和部位。观察器在空位、替换后和强化后三次比较实际铁匠快照和完整英雄属性，检查独立副本。分解提交成功才返回本批实际材料，使用 Common 奖励弹窗及 70043 说明。塔结算绑定实际胜利物品，空格和普通物品清除上次定义。其余界面修正见 [UI](ui/README.md)。
- statue-fix-dev/20261216-105905-2ee0bba2 发现分解入账后的弹窗父画布异常，封片并精确还原。改用现有共享画布截图遮罩。statue-fix2-dev/20261216-110050-83d35dd4 预检通过，含实际单选、演出中取消、奖励卡与材料说明、胜利结算预览。补测领前 00011 与领后 00012 真实章节档的跨键恢复。程序集独立校验词条升、降、同值、不同属性及空位，补齐 Oathx.Widget 引用。重新生成隔离核算索引。修复 OX002 与 OX034 后六系统通过。
- 正式产物及报告均在 client/Library/GameCLI/StatueSystem，ui-apply、ui-dry-run、compile13.json、errors13.json、check-1797419024204-*、chapter-recovery/result.txt、battle 和 isolated。架构遗留单列。

## R2

11:04:26 UTC 冻结 [360 项清单](candidates/R2.json)，SHA-256 9f859adf458e434ebf583a7002402c9e78f9afae2c83cf423531dce051873360。观察器 build.py StatueR2，沿用 R1 两种 route，改用 StatueR2New 与 statue-R2-inventory、statue-R2-chapter。章节从 tower-R1/20261216-094919-8042ff8a/checkpoints/00011.json 待领重入，SHA-256 68e5e0d4dd99b0e466ba311078a0e61e5bc81d452067b6130fa68235680c601f。第一轮 61506、首胜及早期未受影响的入账沿用。

11:10:15 UTC 收束 R2，耗时 5 分 49 秒。[业务与规范](independent/R2.md)、[库存媒体](independent/R2-inventory.md)、[章节媒体](independent/R2-chapter.md)。statue-R2-inventory/20261216-110443-6a36d91f 与 statue-R2-chapter/20261216-110635-ad2f8665 完成 30 个检查点、94 次点击、4 段原片、双恢复。同上目录结构。R1 业务与布局问题修复通过。人工审查退回异步奖励打开前激活检查、退出分两次关闭，以及 70043 说明被自动缩排成一行。无工具中断。

## 第二次集中修复

按 UISystem.OpenWidget、TryGetWidget、CloseWidget(Type[]) 的真实实现区分在途申请和已显示页面。共享奖励在途时 TryGetWidget 尚无实例，故保留本系统申请归属，关闭通过框架 loadingMap 取消，避免影响其他来源。同步通知后重新检查激活状态，退出按归属构建类型数组，一次释放。材料气泡复用原生 33 像素字体，允许两行换行，取消自动缩小。statue-close-dev/20261216-111142-112ac422 开发预检成功并还原。修正 OX018 的空行后 compile15、errors15、check-1797419588945-* 六系统代码检查通过。架构仍为同九个历史分支。资源重制日志 ui-apply、ui-dry-run，四份预制元数据与素材回读见 ui/coverage.json。

## R3

11:13:34 UTC 冻结 [360 项清单](candidates/R3.json)，SHA-256 8725ff24cb259373ba8910f054822878f56f1e5ecbf32766c51d449ec232f00f。最后一次整批交接。观察器 build.py StatueR3，journey.py --observer StatueR3New --route refund --case statue-R3-refund --source client/Library/GameCLI/Continuous/statue-R2-inventory/20261216-110443-6a36d91f/checkpoints/00007.json --sha256 05e54a6cad10a57956f48a16eb89daef469db5729a32560f1efacd14b8d0aaa2。只复验分解奖励、详情、关闭、返回和重启。statue-R3-refund/20261216-111334-ec7619bd 的 5 份检查点、1 段原片和完整恢复均已核验，11:14:16 UTC 停机检查无残留，Console 零错误。

11:15:45 UTC 独立复核完成，历时 2 分 11 秒。[业务、人工规范与恢复](independent/R3.md)和[媒体复核](independent/R3-inventory.md)通过本轮范围。14 次点击，70043 只加 208，详情两行，重开无残留。三轮至此结束。主城既有气泡遮挡与九处条件编译分支未扩改。异步退出按原框架取消机制和代码审查核实，未注入故障。

## 结案回读

tasks-db.mjs --get 逐单回读 MW-044、MW-045 均为 done，各 12 项证据路径均存在。MW-055 保持 planned，仅追加衔接备注。--check 共 78 项，missing、changed、dangling 均为空。未修改其他工单。复算 R3 全部 360 项未变。

实跑使用既有塔验收的合法历史分支，其早期竞技场阶段含当次获准的辅助输入。本次没有沿用该权限，也不作为全新角色从零自然贯通的证明。61505 与强化分两条真实存档路径取证。第一条从开塔到全领及重启，第二条从旧四项全领与六枚库存到强化和战报。当前章节没有自然取得 70044 的验证输入，晋升成功、带词条的双卡比较和满级只作隔离校验。后续任务保留原表及联验条件，未派发。
