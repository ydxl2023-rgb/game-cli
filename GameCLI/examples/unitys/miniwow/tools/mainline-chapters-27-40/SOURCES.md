# MW-056 配置与业务核对

产品基线 f89aa921。开发参考索引检查为 stale，559 个文件。变化涉及 Editor、商店、通用组件、示例和部分本地包，未刷新基线。实查 development 与 client 的 GamePlugin.ReadConfigFiles、TryGetExcelFields，沿用 e2cs 生成的 IConfigData.GetName/GetData 和 Excel 字段匹配。产品加载失败返回 false。未新增运行时类、保存键或网络请求。仅调整现有 Editor 制作入口和表格数据。

## 派发、条件与领取

- [145 项矩阵](conditions.csv) 按 tbchaptertask.TaskId 排列。chapter.py 从工单数据库取原序，交叉检查能力 CSV、tbtask、propTask、已安装配置、奖励与 tbguidetask 成功边。autoUse 空格列出自动使用的物品，空白表示无。basis 是起始证据，实际收据另列。第 33 章仅补 8 项。第 40 章后继 0，保留 41～114 原定义。
- 原 HotUpdate/Zombie/TaskProxy 的 OnChapterInfoUpdateNotice、UpdateTask、TaskReceiveRequest 对应 TaskSystem.InstallTasks、TaskCollectionEntity.AdvanceCompletedChapter 和本地奖励收据。UIMainView.OnClickTaskBtn 和 UIChapterTaskView.OnClickReceiveBtn 分别为场景和弹窗领取。此处按章派发，章内允许优先手领已达标任务。进度与收据分开核对。关联的导航表达式、原对象与消费者见 [MW-076](../task-dialogue-guide-foundation/REFERENCE.md)、[节点表](../task-dialogue-guide-foundation/matrix/guides.csv) 和 [奖励表](../task-dialogue-guide-foundation/matrix/rewards.csv)。历史外部缺口按后续各系统交付复核。
- 62907、63811、63821 的条件为 [-1,0]，HomeVillageEntity.RecordManorGather 只在实际采集到账时调用 RecordManorTask，按处于 Active 的任务分别计数。切换追踪不改变计数。63011 的采集早于 62907 派发，不可沿用。63808、63818 读取对应胜利记录。TaxSystem.RefreshTaxPages 发布实际副本税金 collections，纯挂机无此计数。R5 原有 12 笔，按累计值核查 63499。
- 63601 的 1000040 对应 60021。原 BuildingInteractiveModule.TriggerSetEntranceBubble 经 ConversationManager、UIConversationView.EndConversation 后请求 RequestTaskFinishTalk。现有 RecruitStep 前一步为 63301，组 3052 仅一行 3052001，方向 0，使用原兄弟立绘。RecruitSystem.OnContinue 结束后 ReportProgress，AutoClaim=0。原 GuideManager 和 UIGuideFingerView 的导航提示不计作任务完成。
- 63501 原文字为“提升幽暗沼泽探索等级”，条件实际为地区 4 环形山脉到 5 级。保留文案冲突及原参数。104030、105030 分别为 5、6 区前置，同时需开服第 2、3 天。R5 的建档日为北京时间 12 月 14 日，未调时。UIBossListView、UIBattleEntry.InvalidateStages 与 BattleEntryEntity.Check 均要求前关，68 个目标及前置不可跳关。

## 证据与复现

[前 78 项实领索引](independent/restore/history.csv) 与 [补给父链](independent/restore/ancestry.txt) 对应既有辅助档。唯一输入 Plunder-R5Main/20261217-085710-a7bf465a/checkpoints/00283.json，SHA256 caa0e63ab090dc34386acbe8817dd87c454e0b9aa91810169b2fb5f1ba33c8a9。历史 101002 教程集结无收据见 [旧档核查](../manor-campaign/independent/BASE.md)，不重发。R6 助威败局和打造专项均不并入。秘境 1-2 暂离，70062×20 暂存，战役 1 已领。

[执行清单](route/execution.csv) 与 [塔层表](route/floors.csv) 按 R5 状态计算。三店、医院、旅店和村庄预算共 1096000，金币 1484196。按原有 15 人部署，逐场以实际存活、奖励和收据为准。历史补给不证明自然经济。

本机原件在 client/Library/GameCLI/MW056、ChapterBattles 与 Continuous/MW056-*。在产品根运行 python -X utf8 tools/mainline-chapters-27-40/chapter.py --verify、dialogue.py --verify、battle/config.py --verify。正式导表沿用 tools/town/export-scene-config.ps1，本机仅有 .NET 10，当前进程设置 DOTNET_ROLL_FORWARD=Major。语言表已备份，原外语列为空。源表写入通过 UnityCLI dry-run 和实际写入回读，导表日志 export4.log。旧 103030 的 TutorialTaskID 90513 保持不变，本批任务引用按开放章节选择。


## 抽测与证据边界

以上人数和预算均以原输入为准。运行中用户追加隔离副本满星满级、最高档三槽装备、补资源与高稀有英雄，以及只实打任务目标关和代表关的授权。实际生效范围以 [差异](evidence/supplements.json) 和 [轮次](ROUNDS.md) 为准。execution.csv 和 floors.csv 保留调整前的完整依赖和预算。新增范围内固定关与塔层见 [逐场记录](evidence/battles.csv)。同一副本或塔层的已载入标记不作为胜利或自然来源。仅真实首通场次记录奖励，塔 71 的支线动画不提供主线第二件掉落的图像证明。

配置核验采用 propTask、propLanguage、propCommonText、propRecruit、propExplore、propFight 的正式写入和导出。[独立检查](independent/restore/R1-audit.txt) 及 [资产链](battle/README.md) 分别涵盖任务顺序、配置字段、角色、技能、房间、预览与实际引用。MW-071 与 MW-073 仍为 planned，本批就绪结论只覆盖上述资源与实测场景。全局检查遗留项及人工复核见 [独立报告](independent/restore/R1.md)。
