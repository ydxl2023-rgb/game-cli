# MW-079 收尾开发自测 · 门槛与最高级实测前置

2026-12-30。只对本机隔离测试证据运行。未启动独立验收，未操作正式编辑器和个人存档。以下路径相对 miniwow。工程开发基线检查为 stale，未改写共同基线。

## 检查点来源

[scan.py](scan.py) 按当前北京时间读取 client/Library/GameCLI/Continuous 下项目检查点，不改时钟。[扫描结果](scan.json) 覆盖 3471 份文件，其中 778 份村庄有 63213 收据，25 份同时为第 113 章。778 份均为 2026-12-14 的开服锚点，当天第 17 天，试炼锚点为 739964（本地 12 月 15 日起计，第 16 天，规定 7 天的窗口已过）。已领档最高地图仅 7，未出现满足第 22 天或活动有效期的候选。该筛查不为全部历史来源签收。

- 第 32 章任务 63213 可领，见 [MW-056 交付](../../../mainline-chapters-27-40/evidence/delivery.csv) 的 32,13,63213 行。Plunder-R5Main/20261217-085710-a7bf465a/checkpoints/00170.json 已满足但未领，历史下一份 00171.json 已领 10000 金币。前后 SHA256、任务状态、收据、余额、父轮恢复三标均已核验。当前仅满足任务锁定到领取的操作条件，不能用于证明第 2 天自然跨日。
- 第 113 章原档仅至 106008，未获得地图 7 或 8，保留原档不动。
- 地图 7 接续取 [DFIX500-R1 来源索引](../../../fixed-battle-expansion/area11-20-500/quick-sessions.csv) 的 20261218-070402-394e7b8c/checkpoints/00009.json，属第 40 章历史辅助档，非自然经济。SHA256 见 [verified.json](verified.json)，核对 exactNamespace、exactTyped 和 backupActive。该档已领 63213，真实首通至 107007，地图 7 已开。地图 8 要求第 5 天及 107040 首通，见 [地区门槛](../../../fixed-battle-expansion/area06-10-174/AREA-UNLOCK.md)。

## 离线生产业务

沿用 development/FightManager 的战斗实体与运行时分工。development 仅有战斗框架，实际算法、数据和持久化以 miniwow 生产程序集执行。对照 XEntityManager.QueryEntity 的实体类型键、BattleEntryEntity.Select、Gather、BattleSystem.OnFinished、HomeVillageEntity.SettleFight、InitializeExploreAreas。复用 [原离线工具](../../storage/Run.ps1) 的配置装配、实体注册与 Mono x64 入口。用 [Run.ps1](Run.ps1) 配合 [GateChecks.cs](GateChecks.cs) 运行已编译的 MINIWOW_OFFLINE 程序集 c2a761f1-651a-41e3-878a-b34aed4ce1d4。离线不启动战斗摄像机、HUD 或任务消息循环，不是窗口或自然经济证明。战斗由真实部署与装备输入直接生成，未调用任何手工存档写入或状态覆盖接口。

原始证据根为 client/Library/GameCLI/RelicSystem。

1. gates-054d4e18408d4aad85848d768f327f8e 中的 provenance.json、battle.log、107008.json 至 107040.json、reopen.log。首次连续 33 胜，33 份独立战报均三路取胜，合计 316 回合，逐场结算后重复提交被拒绝。未添加英雄、战力、资源或任务。地图 8 已解锁，当前选择仍为地图 7。新进程重读保留。
2. Run.ps1 -Resonance 通过 [duplicate.py](duplicate.py) 在新目录复制上一步已封存数据库，源和副本的字段导出一致。gates-b28bd7734b994147bbaba68812a7b939 的 draw-0.json、resonance.log、verify.log、checkpoint/ 对应窗口操作前置。第一池正式十连，21 券降至 11，获得 20011 巫毒面具、30005、30004、30006，同批重复 30005 转为 30 个 180005。190003 从 92 增至 93。仅通过 CreditGmBalance 补给 190003 × 127、190002 × 320。TryCraftRelicMaterial 按配方消耗 3600 金币和 180 个 190002，产出 36 个 190001。TryProgressRelic 逐级实升巫毒面具到 29 级，剩 5 个 190001，对应第 30 级需求。未提交 30 级。跨进程复读通过。仅将该档再次镜像至独立测试目录后用于窗口操作，不改这份原证据。重跑会重新随机抽取，不固定结果。
3. 在 miniwow 目录执行 python -B tools/relic-system/closeout/gates/verify.py 可独立只读复算 [校验结果](verified.json)。逐笔核对 33 份完整战报、胜场、收据、波次、SQLite 完整性与两份数据库哈希，并核实新增抽取、配方和共鸣后的逐项库存守恒。两份档的任务、战报、首通、战斗收据完全一致。

未创建临时 Unity 工程或性能构建。单次运行的 gates.exe 为同目录离线测试探针，原始档和证据留待后续独立复核。
