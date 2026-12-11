# Miniwow 本地战斗接入交接

2026-11-30。接手对象是 Miniwow Unity 客户端，第一批目标是修订已交付的 MW-024 首关 101001。先读取项目根目录的 AGENTS.md 和 [Miniwow 集结战斗约定](../../skills/miniwow-project/references/group-battle.md)，开发按[战斗开发 skill](../../../../../skills/oathx/system/battle/development/SKILL.md)，独立复验按[战斗验收 skill](../../../../../skills/oathx/system/battle/acceptance/SKILL.md)。

## 从哪里开始

从 GameCLI 仓库根目录进入 `examples/unitys/miniwow`，用 PowerShell 7 查询当前工单。改 Unity 前按项目指引复查 development 源码漂移和相关 API。独立评审时基线状态为 stale。

```powershell
node tools/development-tasks/tasks-db.mjs --list
node tools/development-tasks/tasks-db.mjs --get MW-024
node tools/development-tasks/tasks-db.mjs --get MW-025
```

交接日数据库显示 023、024 为 done，022 为 review，020 为 in_progress，015、017 及 025–031 为 planned。将整改证据关联到历史 024；是否新增工单、使用哪个编号由实际排期确定。[任务定义与状态维护](../development-tasks/README.md)

## 基线和判定依据

- 原客户端按本场分组、实例 ID 与模型配置装配角色，按交战、回合、动作、效果、目标播放。固定 Boss 的结束结果获胜才记通关。原表 101001 至少赢两路；任务 60111 手动领取货币 70001 × 400。[原包依据](../../research/config-study/FIRST-BATTLE.md) · [战报研究](../../research/code-study/GAMEPLAY-STUDY.md)
- 本地 v2 已能选关、播放三路、显示胜败、回城和领奖。固定回归基线使用 v2 配置和原有探针。Prepare(true) 历史结果为胜 3/3，三路剩余生命依次为 65、58、44。Prepare(false) 为胜 1/3，剩余生命为 0、0、44。初始金币 19000，首胜手领后 19400。重构前记录本次配置版本、实际入场名单、开场生命和有序动作，分别核对胜败。原 v1 的伤害与波次仅用于历史追溯。[配置源表](../../config/propFight.xlsx) · [历史验证与录像](README.md)
- 两项产品选择仍待决定：中断后放弃还是续播，以及原服缺失的技能公式与同时触发顺序。先落实两种中断策略共有的约束，即未提交场次不能新增通关或奖励。具体类名属于设计建议。

## 按顺序实施

下列步骤是待落实或待复验的工作。每步记录实际版本、操作和结果，交接给下一位时标注最后完成的步骤。

| 步骤 | 从现有入口改起 | 交付及复验 |
| --- | --- | --- |
| 1. 入场与身份 | BattleEntrySystem.OnSelect / OnGather 当前读配置第一项。按已选关卡 ID 路由，由实体校验已拥有、可出战、实例唯一，固定有序名单、模型配置 ID、初始属性和规则版本。 | 两名不同血量英雄换位，开场后修改原名单，核对本场模型、动作和结算仍对应本人。缺员、重复或治疗中拒绝开战。 |
| 2. 本地战报 | 拆分 FightReport.Resolve 的计算与结果，沿用 v2 普攻与反击。每路保存交战和回合，每个动作保存施法者、按序效果及各效果的目标列表。区分规则与存档格式版本。 | 相同输入得到相同有序结果；旧 lastFight 可读，已有 passedStages、余额及领取收据保留。合成群伤两人再治疗一人的播放样本可先验证数据结构。 |
| 3. 场景播放 | FightRuntime.OpenRooms 当前按 heroes[i] 取模型，BattleLaneView.Tick 以固定间隔推进且查当前配置决定血条上限。改用本场快照、动作完成信号和实例映射，沿用三路预制及现有生命周期。 | 检查长动作、换房间、1×/2×、旧报告在配置更新后重播。加载失败、中途退出立即重开时观察旧回调，新场继续有效；回城后房间和相机回到基线。 |
| 4. 进度提交 | BattleEntrySystem.OnStarted 当前直接调用 HomeVillageEntity.SettleFight。后者只比较 lastFight.attemptId。改在所有路线结束时校验有效场次，将场次收据、战报和通关集合一起保存，再刷新任务。 | 首次入场、最后一路结束前均未通关；胜利提交后未领奖仍为 19000，失败仍可重试。手领、重复领取和重登后检查余额。提交 A、B 后重发 A，最近记录仍为 B。 |
| 5. 接入现有规范 | 实体返回业务状态，UI 选择文案；停用先退订再释放；按共享规则复查数据构造、关闭 Widget 和编辑器模型绑定。 | 跑代码与架构检查、Unity 编译、Console 及游戏内复验。开发证据交另一名验收者，逐项记录通过、失败、未执行或不适用。 |

源码入口：[战斗模块](../../client/Assets/Scripts/Systems/BattleEntry) · [村庄存档与结算](../../client/Assets/Scripts/Systems/Home/HomeVillageEntity.cs) · [场景与模型预制制作](../../client/Assets/Editor/MiniwowBattleSceneSetup.cs)。

## 验证与移交

从 miniwow 根目录依次运行以下命令。代码检查和架构检查共用分析器构建目录。UnityCLI 使用本工程已打开的编辑器。

```powershell
$env:DOTNET_ROLL_FORWARD = 'Major'
node ../../../integrations/codex/cli/gamecli.mjs verify code --project p-fac9bb57-0a72-4db3-9f48-7d42e95f37a3 --system BattleEntry
node ../../../integrations/codex/cli/gamecli.mjs verify architecture --project p-fac9bb57-0a72-4db3-9f48-7d42e95f37a3
./client/Library/UnityCLI/UnityCLI.exe --project ./client --format json compile --wait
./client/Library/UnityCLI/UnityCLI.exe --project ./client --format json console --type error --count 10
```

首关专项可在 Play Mode 备份 PlayerPrefs 后运行 MiniwowFirstBattleProbe.Prepare，进入主城并依次点击选关、选择、集结、倍速、回城、任务栏。用 Snapshot 观察战斗中和领奖前后的持久状态，用 BattleObjects 比较场景及房间数量。额外检查相机实例和主城交互。测试结束在退出 Play Mode 前调用 Restore。换位、多目标、迟到回调和 A/B/A 属新增复验，需在改造版本保留对应输入与实际输出。[历史 UnityCLI 操作记录](scene-evidence.jsonl)

交接记录至少写明：规则和配置版本、实际改动入口、通过及未通过的用例、日志或录像路径、旧档恢复结果、剩余问题和下一工单。MW-025 使用新号自然完成 18 步，首关隔离档只用于专项回归。

## 接到后续 MW 工单

| 工单 | 衔接方式 |
| --- | --- |
| MW-025 | 核对三个直接依赖 015、017、024，并从新号验整章经营、战斗和奖励。 |
| MW-026 → 027 | 026 已涉及集结 101002，届时按所选 ID 路由必须可用，并证明集结本身不会增加通关。027 再验实际胜利和领奖。技能与 Buff 的真实用例可单列排期，依据所选原表配置确定范围。 |
| MW-028 → 029 | 028 覆盖副本结算、税金、制造与装备交易恢复；029 验更多英雄的装备覆盖和 101003/101004。分别统计已拥有英雄、装备人数及关卡完成。 |
| MW-030、031 | 两者均依赖 029。030 拆解第七至 114 章新增机制与可配置内容，031 从新存档回归前六章与跨模式恢复。 |
