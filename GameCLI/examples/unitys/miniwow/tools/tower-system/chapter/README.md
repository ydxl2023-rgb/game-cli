# 第 15 章入口及矿口营地

## 派发、引导与奖励

原表位于 `research/config-study/tables`，原客户端方法位于 `research/code-study/managed/decompiled/HotUpdate/Zombie`。依据 `tbchaptertask[15]`、`tbtask`、`tbguidetask` 及 `tbfeatureunlock[1040]` 核对发布子序列。保留 61501、61502 的定义、进度与领取结果，接续 61506、61507。第 15 章 NextChapterID 维持 0。原序列的 61505 只保留定义，留待圣印装配阶段。

| 位置 | 真实条件与引导 | 领奖边界 |
| --- | --- | --- |
| 15-3 61506 | PassedBattleId(102001)，1004049 至 1004052 从探索到矿口营地 | 通关后单独领取 70001 × 2000。村庄提交在领取任务时调用 StartTower，弹窗按原表显示“符文之塔”和 Function_7。 |
| 15-4 61507 | ClearDesignatedDungeonChapter(10001)，1035001 至 1035005 从试炼进塔、快捷上阵、出战 | 读取指定层的胜利记录，手动领取 610102 × 1。塔层首次通关收益另计。 |
| 后续通关任务 | 1035006 至 1035009 直接走已有布阵的出战按钮 | 当前不发放后续主线任务。 |
| 26-2 62602 | SweepDungeon，1054001 至 1054004 走扫荡入口及确认 | 按任务 ID 读取激活期内累计次数。原条件无指定层，当前不派发。 |

[tasks.csv](tasks.csv) 列出第 15 章矿井、全部 22 个指定层通关任务和 1 个扫荡任务的位置、参数及导出引导动作。原 TaskProxy.GotoTaskGuide 用 JumpType 启动引导，RequestTaskInit 接收章节列表和已完成 ID。项目以 TaskGuideRunner、TaskFingerAction 解析表内的真实点击目标，以 TaskCollectionEntity.RestoreSnapshot 恢复旧任务并补发配置内缺项。VillageTaskObservations 从村庄的 TowerProgressFor 读取已提交结果，经 XPluginUtility.FireEvent 发送 TaskProgressReported，TaskEntity.Apply 作绝对进度匹配。UIFeatureUnlockView.OnShow 从特性表取图标和名称，本地沿用 HomeFeature 和任务奖励关闭后的开放队列。

## 矿井关卡与原生资源

- `tbbattlearea[2]` 的开启条件为 101012，首个固定关为 102001。UIExploreMapView.CreateFixedBossCom 使用区域首个固定 Boss 的 ID 作为 MapCell 名，UIBossListView.OnShow 读取区域文案并在无署名时清空署名。UIBattleEntry 按当前区域恢复 BossLayer 的键和原坐标，沿用工程的 1.5 倍画布标尺。原 GroupMatchRequest 对应项目现有集结与战斗流程，只有战斗胜利写入通关记录。
- 原 `tbbattle[102001]` 给出 map_1、怪物组、波次、三队中胜两队、奖励 70047 × 2 和 70008 × 100。原服务器具体排怪缺失，沿用已安装 101012 的版本 4 固定战规则和缩放字段。三路采用同一组固定波次，按原组顺序取三只普通，再取一只普通与两只精英，末波为 50013。未将此选择当作原服随机结果。
- `assets.py` 从原 room bundle 及本机已校验的 cache106 特效包生成 Library 中间件。30106 至 30112 分别核对 30190 至 30196 的原模型与攻击播放 ID。50013 用 NativeGeometry 实测 moster_11_shouling 的骨架与动画，核对原技能攻击、命中和粒子着色器程序 1、24、110。原始包及导入文件散列、模型与场景身份见 [references.json](references.json)。
- 开发预检发现 BattleLaneEffects 的整数播放映射已绑定，但 BattleLaneView.AdvanceCastTimeline 另需按资源名索引。缺少 `skill/e_skill_monster_11_skill` 会阻断结算，静态追查同时发现 `skill/e_skill_monster_11_attack`。BindMineTimeline 向 map_1 的 sourceParticleKeys 和 sourceParticlePrefabs 加入两个原件，并核对 sourceCastEffects 的引用一致性。verify.py 同时检查有播放表定义的房间动作所需命名特效和声音。

## 复核

从产品目录运行。正式重建依次执行 `python -X utf8 tools/tower-system/chapter/assets.py`、`issue.py --apply`、`mine.py --apply`，后两个脚本均在同目录并经 UnityCLI Excel 生成预览和应用计划。使用 `tools/town/export-scene-config.ps1` 正式导表。由唯一 Unity 操作者通过 `Library/GameCLI/BattleSystem/assets.request.json` 分别执行 mine-plan、mine-apply。已有旧版 map_1 可单独执行 mine-timeline 修复命名绑定。

```powershell
python -X utf8 tools/tower-system/chapter/mine.py --verify
python -X utf8 tools/tower-system/chapter/verify.py
& ./tools/tower-system/chapter/recovery.ps1
python -X utf8 tools/tower-system/access.py
```

[recovery-result.txt](recovery-result.txt) 来自独立 Mono 进程加载本地已编译的 Assembly-CSharp 与四张正式导表。对 assisted 章节 14 归档和竞技场 R3 五份历史归档逐项检查任务状态、进度、锻造基线、跟踪目标及防重复派发。R3 终档中的 99 条任务记录全部保留，跟踪切到 61506。另用无奖励接收者的分离任务实例检查条件、身份、非指定目标、零计数和重复提交。此项不操作用户存档，不验证奖励落盘。

`access.py` 默认只校验整体历史档及来源恢复记录。R3 终档为历史辅助路线，已通过 101012 且处于区域 2，已领 61502。真实运行由唯一操作者在原全档保护与恢复流程内执行。历史归档、离线验证与本次实际操作分别记录，独立验收和实机结论以系统总台账为准。

## 开发预检边界

首份记录位于本机 `client/Library/GameCLI/Continuous/tower-access/20261216-092550-46513c05`。从竞技场 R3 终档实际进入矿井并完成集结、出发和继续，随后遇到上述命名特效异常，未完成结算。该次 `restoration.json` 的 exactNamespace、exactTyped 均为 true，backupActive 为 false，录屏进程为空，Unity 已停止且未暂停。

`mine-timeline` 返回 ok 并列出两个原始键。修复后静态复核了房间内 55 个整数播放键，关联表定义实际需要 19 种施法资源名、1 种声音名，相应引用齐备。后续开发预检加入重复错误检测，在战斗等待中遇到持续异常时提前退出并走全档恢复。本记录的静态检查不替代修复后的实机结算和独立验收。
