# 历史证据与遗留工单

2026-12-17，main，99e2b7c6。运行 `python -B tools/full-game-gap-audit/history.py`（产品目录）。只读 tasks-db.mjs 的 --check、--list、--ready 和逐单 --get。只写本目录。无 Unity 操作，无新轮次。

## 实时范围

78 单，46 done、11 blocked、6 in_progress、4 review、11 planned。32 单未结。定义检查 missing、changed、dangling 均为空。ready 仅 MW-001、030、051、071、073。逐单标题、条件、未结直接依赖、范围结论和报告入口见 [legacy-issues.csv](legacy-issues.csv)。[ticket-index.csv](ticket-index.csv) 存定义摘要、执行备注与证据指纹。done 只支持原条件，尤其 076 按用户批准拆分基础结案，077 用户确认结案，不能把历史全系统未签项抹掉。

[historical-links.csv](historical-links.csv) 记录可解析的项目内历史证据引用，跨工作树路径按产品相对路径对照，保留重复引用。681 条中 650 条文件存在、21 条另有 Markdown 摘要一致、10 条当前路径不可定位。涉及 012、013 导表日志，019 医院边界两份，020 探索三份，024 首战录像和归档，067 建筑轮次文件。优先从原交付目录找备份或同一候选替代证据，缺证本身不推翻交易，也不能据路径存在推定内容通过。未抽检全部原片。报告内路径相对产品目录。

## 关键更新

- MW-054 原三轮后与 078 联合三轮，见 [联合台账](../mainline-chapters-11-14/ROUNDS.md)。自然 47/96 停在 60980 出发未受理，前三段有采样阈值工具失败，不能单凭中断归咎于产品。辅助 96/96，最初四项无独立物品回执。后续 [质量 R5](../quality-01-14/R5-REPORT.md) 22/26 项在限定范围通过。Q06 在 [12月16日](../quality-01-14/20261216-home-guide-gm.md) 明确允许各自等待气泡重叠，不再用旧互斥标准，HUD、收益遮挡须分别复核。Q10 真实图纸报价仍缺合法操作证据。Q22 右侧价格遮挡、Q26 医院首帧缺图（H 22.179057 至 22.210063）保留。Android 触摸超时与 Editor 拖动修正不得等同真机回归。
- [每日](../quality-01-14/BRANCHES.md) 旧七类依赖须分两层。当前 client/Assets/Scripts/Systems 全查 ObserveDaily，HomeVillageEntity.Daily.cs:135、Dungeon 分部 261、Inn 分部 132、主文件 1016、BlacksmithEntity:668、RecruitEntity:429 及 Dynamic:377 仅登录、副本集结、收款、招募。塔、竞技场、采集、抢夺、秘境扫荡、助威已有不同程度玩法，仍缺对应的每日提交，藏品抽取还缺玩法。80003、4、7、8、9、10、11 仍不可由这些入口计入。按现有四类理论 40，30 已实领，60/90 不可达。
- [055 R11/R12](../mainline-chapters-15-26/REPAIRS.md) 更新了 056 DELIVERY 开头沿用的旧 62202 阻断。按确认改为指向能增加部位的圣印并实测，16 个领取缺片用独立副本补核，未合并账本。24 次隔离恢复。88 项保持，历史战斗动态、自然经济、前置与 042/046 仍分开。竞技场 [Insets](../arena-system/ROUNDS.md) 已清除上下漏底，切长屏榜单下方空 207.5 px 未证修复。
- [056](../mainline-chapters-27-40/DELIVERY.md) 145 项分为辅助历史 78 与实领接续 67，包括预检，非全自然。R2 四片加载页无效。R3B 63825 实收金币 1108466→1118466，R4 九个隔离样本与 R5 三个专项不增交易。63501 原文冲突、055 依赖保留。架构默认 incomplete，三组符号补查无问题，不等同平台构建通过。
- [竞技场](../arena-system/README.md) 本地机器人初值 1000 胜 +30 败 −2。[战役](../manor-campaign/DELIVERY.md) 单人队长、空队友席。[助威](../manor-plunder-cheer/DELIVERY.md) 双向本地邀请，无首充门槛，R6 覆盖离线败局。[首充](../first-recharge/DELIVERY.md) 限未购买查看。均不可外推至平台、真人和支付授权。

## 原件抽核

[复算](history-check.json) 对照 [CLI](../mainline-chapters-27-40/evidence/cli.csv) 108/108 文件摘要相符，[R5](../mainline-chapters-27-40/evidence/R5.csv) 三组原 MP4、video-timestamps.tsv、restoration.json 摘要相符，逐值和命名空间精确，停止未暂停，无备份或录制进程。actions.jsonl 共 10 次派发，transactions.jsonl 三组前后分别保持 281、308、326。原件位于 client/Library/GameCLI/Continuous/{case}/{run}。末组 first.png 可见 4/4、首屏三行已完成、41/42 锁定，005-initial-first 和 006-initial-again 两份快照均四项已领。原片时间见 [独立审片](../mainline-chapters-27-40/independent/media/R5.md)，7.849 与 10.899 两次打开。此处核原件及索引，未重播或运行。

对 [R5 候选](../mainline-chapters-27-40/candidates/R5.json) 的 363 个覆盖文件复算，357 份字节相符，另 6 份见 history-check.json。TaskSystem.cs、TaskSystem.Chapter.cs、UIBattleEntry.prefab 与三份脚本即使统一全 LF 或全 CRLF 也无法匹配。冻结依据为 f89aa921 上工作区文件摘要，缺少六份当时完整副本，不能判定实质内容变化或排除混合换行。历史结果只签当时版本，优先找回原件比对，再决定受影响的任务页、集结页复核范围。
