# MW-042 对战和战报开发核对

2026-12-16。这里只记录开发阶段的隔离核对，正式验收归 MW-042 统一台账。未操作 Unity、用户存档、系统时间、任务资格、工单或录屏。

## 方法和边界

|依据|接入和差异|
|---|---|
|development 的 FightRuntime.InitStateMachine、LoadLevelAsync，目标 BattleEntryEntity、FightRuleSnapshot、FightResolver、BattleLaneView.Open/Tick/Close|参考运行时管理单一场景生命期。Miniwow 的现有战报、角色、技能、逐目标生效、投影、资源销毁更完整，复用目标能力。竞技场不装载副本、集结、波次奖励和税款。开发参考漂移检查为 stale，559 个文件、196 项差异，保留旧基线。|
|Zombie/PvPArenaProxy.StartBattle、RequestViewVideo、QuitBattle，Battle/BattleUtility.BattleMetaToData 第 225、255 行|原服务下发已决定的战报。离线版在事务前调用 ResolveArena，结果保留 attemptId、结果和一场交战。先按编队顺序分配实例与 slot，再按原方法对进攻角色稳定按等级降序入场，防守方保留原顺序。双方可有相同英雄，实例号正负分离，技能与属性依实例绑定。全实战路径不把空战报或加载失败作为快速结算。离线无被真人攻击的录像，重看自己的进攻无需交换双方。|
|UIPvPArenaPrepareView.OnClickChallengeBtn、SortHero，tbRankPvpRobot.Heros、tbRankPvpRobotHero.Hero/Lv/Star/Power/Attribute|空队或重复玩家拒绝。玩家读取当前 BlacksmithAttributes 中等级、星级、穿戴、词条、技能。机器人取真实行的 4100、4101、4107、4110 和其余属性类型，按实际星级查 HeroSkillMap。基础绝对值不再叠加玩家成长、装备或 4112～4114。Power 为显示值。|
|FightRule 201001、FightResolver.NormalizeHero、PrepareMechanics、OrderParticipants、TakeTurn、ClearMechanics|缺服务器计算，沿用本地 v4 数值、顺序版本 5、按收据生成的目标选择流。双方满血投影，双方伤害除数都是 1。角色技能、反击、冷却、盾与 Buff 由共用解算器产生。最多按原 MaxRound 的 15 回合。仅进攻方仍存活且防守方全灭视作胜利。满血、百分比去重、超时按未胜处理是本地实现口径，不能视作服务端公式。|
|Zombie/ArenaBattleController.Init、CreateHero、WalkInMap、ToNextRound、Destroy，UIPvPArenaBattleView.HandleNotification|读取预制 ArenaBattleScene 的双方位置 ±0.7、0.35 和相机位置。房间使用原有相机投影覆盖底图，保持 8.8 世界单位水平宽度。双方各走 5 单位、2 秒后等 1 秒，按战报回合、动作和实际生效帧播放。普通 1 倍、快速 1.5 倍只影响表现。英雄双方显示血条并关闭士气，合计 HP 仅加实际生命变化。最后一动作后进入结果，不播副本金币或离场。跳过、页面停用和自然完成互斥，关闭清理 DOTween、Spine、弹道、特效、血条、相机和 RenderTexture。|
|UIPvPArenaStatisticView.OnShow、RefreshHeroList，UIPvPArenaRecordView 的 RequestViewVideo|原服提供 attack/defend 逐人 damage、resistDamage、heal。本地按被作用实例和真实 effect.sourceId 汇总 HP 与被吸收盾伤，治疗只计实际回复。回放与统计均只读，事件不改经济或任务。|

## 正式资源和复现

运行位置为 Miniwow 产品根。prepare.py 复用 hero-system/completion 和 prebattle-fidelity 的原版读表、挂点、特效采集。唯一 Unity 操作者统一导表及构建。用本机 client/Library/GameCLI/Continuous/cache106 的原包。准备步骤如下。

1. 运行 python tools/arena-system/battle/prepare.py，输出留在 client/Library/GameCLI/ArenaSystem/battle。已装表会只产生剩余差异。首次原始新增方案保留为 first-plan.json，FightModel 与 FightModelSkill 各 15 行、FightPlay 22 行、FightProjectile 11 行。用既有 tools/hero-system/completion/apply_cli_plan.py 经 UnityCLI 校验并应用差异，走 tools/town/export-scene-config.ps1 正式导表。没有修改 HeroResource 开放状态。
2. ArenaBattleSetup.Build 由竞技场界面构建调用，沿用 UIFight 引用的投影组件及战斗房间模板，创建独立房间。29 个战斗模型中复用 25 个已有资源，146、149、150、151 的 12 份 Spine 输入由缓存同版提取。47 个动作映射涉及 44 个特效路径，新增 18 种原粒子，69 份依赖按哈希核对。新模型的 DisplayHeight 填原 Text 挂点高度，战场实际使用每个原生网格变换和 Text、hit_1～3 挂点。实际骨架边界另见 evidence.json。导入和画面最终结果由主操作者留原始证据。
3. 运行 python tools/arena-system/battle/geometry.py，调用项目 Spine 解析器，以实际已装或暂存骨架、图集执行动作名和非零几何检查。29 模型共 193 个角色和动作组合均存在。检查没有替代运行时 Shader、朝向、速度、原画或 MP4 审查。离线构建有第三方 SkeletonBinary.cs 的 CA2022 诊断。
4. 运行 python tools/arena-system/battle/check.py，通过现有装备隔离 DTO 和导出配置调用实际生产 ResolveArena 与 ArenaBattleStatistics。夹具使用表中 1 级单英雄与 60 级五英雄的基础属性，身份与装备编号只为隔离序列化构造。没有修改玩家存档或伪造竞技场入口。

## 隔离结果

实际逐一解算 1,053 个机器人队伍，合计 34,233 个战报动作，胜 363、负 690。同英雄不同星级的对位 159 个。核查每动作作用目标、HP 连续性、结果与生存状态一致，覆盖 29 个英雄、46 个动作键及 5 个状态粒子键。抽 12 份战报经 CapturePlayback 完整序列化逐字匹配，双方统计守恒，非法目标和重复英雄均拒绝。抽样最大 JSON 为 136,072 字符。没有据此推断胜率、重启、领奖或真实用户战力。

evidence.json 记录文件 SHA-256、原包 PathID、资源引用、动作和隔离汇总。原始本机输出为 client/Library/GameCLI/ArenaSystem/battle 下的 isolated-run.txt、check-spine.log、spine/bounds.json、assets.json、effects-source.json、effects-imports.json、first-plan.json。开发记录哈希只对应本次开发测试，正式冻结清单以主台账为准。
