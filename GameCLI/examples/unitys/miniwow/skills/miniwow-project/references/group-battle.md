# Miniwow 集结战斗

本页适用于原版集结战斗的客户端还原。复查反编译材料时，从 [代码研究记录](../../../research/code-study/GAMEPLAY-STUDY.md)和[首战原表记录](../../../research/config-study/FIRST-BATTLE.md)进入对应方法。研究产物缺失时按[代码研究入口](../../../research/code-study/README.md)定位或恢复。

| 原版依据 | Miniwow 开发与验收口径 |
| --- | --- |
| HeroProxy.GroupMatchRequest、GroupBattleController.CreateHero | 按当次分组创建各路，角色 cfgId 查英雄 FightModel，本场 idx 标识动作对象。验收时交换两路英雄，对照模型、血量和结算归属。 |
| BattleUtility.BattleMetaToData、GroupBattleController.ToNextAction / ToNextRound / ToNextFight | 每路按交战、回合、动作推进。前一动作播放完成后才推进，换房间时保持英雄身份。用同一份战报分别播放 1 倍和 2 倍速，对照目标与结果。 |
| BattleCharacterEntity.GetSkillPlayCfg / BeHit、BattleBuff.Init | 技能 ID 查播放配置，按战报逐目标表现伤害、治疗和 Buff 变化。覆盖本轮实现的效果，保留原包动作、朝向和受击画面对照。原服触发冲突及伤害公式缺少证据时，独立记录本地规则与版本。 |
| DungeonProxy.EnterGroupBattle / RecordProgress / FinishGroupBattles | 入场取得战报、记录播放进度、接受最终结果有独立时点。各路结束后处理最终结果，固定 Boss 获胜才记通关。离线预计算得到胜负时，进度仍要等最终结算提交。 |
| 原表 tbbattle[101001]、tbtask[60111] | 首关至少赢两路。首次入场至结算提交前观察未通关，胜利后回城手动领取 400 金币。重复领取余额不变。另验战败、中途退出和重新登录。 |

上述路线下标错配、开战即通关是早期MW-024的历史缺陷，不能继续当作当前实现事实。当前FightRuntime.OpenRooms按冻结formation中的成员身份/模型创建房间；BattleEntrySystem.OnFinished先核当前Runtime真实完成身份，再沿HomeVillage.SettleFight按场次提交，胜利才报告通关。换位、结算前不通关和重复/迟到拒绝仍是回归判据，但不得为复现旧设计而改回现有机制。既有首关资料见[首战交付记录](../../../tools/first-battle/README.md)；后续多人、101003/101004与英雄138增量见[能力批次交付](../../../tools/next-capability-batch/DELIVERY.md)及其独立报告。能力专项通过不等于自然第四至六章通过。随机材料副本与税金已按2026-12-06用户修订答复批准，其精确本地规则以[本批方案](../../../tools/development-tasks/NEXT-DUNGEON-TAX-BATCH-PLAN.md)为准；旧报告的未批准描述仅保留历史边界，不重复询问。

## 本地计算如何接入项目规范

沿用[共享编码规范](../../../../../../skills/oathx/development-rules/SKILL.md)和[运行时约定](runtime-conventions.md)。手写类型按现有系统目录放置，沿用命名、私有序列化字段、英文 XML 注释、枚举、导表和 VM 绑定约定。BattleEntryEntity 校验出战资格并返回业务状态，BattleEntrySystem 编排请求与结果通知，FightRuntime 持有场景和播放资源，Widget 负责显示和输入。业务通知走既有应用事件；战报中的每次攻击和受击是可保存的数据记录。可独立验证的纯数值公式允许使用普通 C# 方法。

本地计算增加以下审查项，按实际交付范围验证：

| 边界 | 编码约定 | 验证方式 |
| --- | --- | --- |
| 入场 | 固定场次 ID、规则版本、阵容和本次使用的配置。区分参战实例 ID、模型配置 ID、路线和槽位。输入集合取独立快照。 | 交换两路角色，开战后修改原阵容，核对本场参与者、属性及模型。 |
| 推进与数值 | 由对局持有可变战斗状态，按明确的交战、回合和动作顺序推进。记录公式单位、取整位置和同一时点的处理顺序。随机先核已有本场身份与机制；当前从已有attemptId派生局部LCG流、效果冻结入报告，不新增冗余持久seed或触及招募随机流；缺失的原服PRNG不冒称已恢复。 | 固定配置、初始状态和实际场次身份，重复计算并比较有序战报与最终结果；实际Swap仍保留同attempt。Unity帧率和播放倍速只影响表现时长，不重抽目标。 |
| 效果 | 动作记录来源、技能或普攻类型及有序目标效果。每个效果能定位目标并还原结算后的状态。实现持续效果时明确施加者、承受者、层数、到期时点及刷新或移除语义。 | 使用同一动作作用于两个目标的用例。涉及 Buff 时另测两个来源、重叠和到期。缺少原服依据的数值或触发规则注明本地版本。 |
| 战报与存档 | 播放消费只读结果。区分规则版本与战报格式版本，变更已保存的 lastFight 结构时兼容旧档。最终结算按场次去重，任务领奖沿用任务收据。 | 加载改造前的存档，比较通关和收据；重复播放、重复提交结束结果、重复领奖分别验证。是否支持中途续播仍属产品决定。 |

## 类型设计建议

以下名称用于按实际缺口评审，沿用已有FightReport、FightAction、FightRound、FightEffect和配置导出类型。当前解算由FightResolver承担，不为符合历史提议另加会话包装或重复生命周期。

| 类型 | 所有者、数据与引入条件 |
| --- | --- |
| FightParticipant | 本场参战者快照，含实例 ID、配置 ID、阵营、路线、槽位和初始属性。计算与模型装配共享身份。 |
| FightEncounter | 一路中的一次交战记录，关联路线、波次、参战者和有序动作。已有 FightAction.round 表达回合顺序；需要独立回合数据时再提取回合类型。 |
| FightEffect | 一个动作内的一组效果，如一次群体伤害。FightAction 按顺序保存效果，每个效果按原序保存目标列表，每个目标保存本场 ID、变化量和结算后状态。同一动作中的后续治疗归入下一组效果。 |
| FightResolver | 当前纯C#解算机制，接收已冻结快照/规则与场次身份，产出FightReport。规则计算可脱离Unity场景验证；历史FightSession只是提议，不是当前必须新增的类型。 |
| FightSkillState、FightBuffInstance | 接入真实技能时按需引入。前者保存某参战者的技能 ID 和剩余冷却，后者保存一次施加的来源、目标、层数与剩余期限。技能和 Buff 的定义仍走配置表。 |

用现有FightReport/FightAction承载完整结果与有序效果。当前已经有FightFinished携带完成报告、FightClosed携带所属Runtime，分别验证最终结算与关闭/中途退出；不要按历史提议另建同名通知。当前没有FightStarted类型，也不能将“开始”当作可提交胜利的凭据。

## 首关修订基线

MW-024 v2（每路两波各三只，随后Boss）保留为原101001旧规则/旧报告兼容基线，MW-023 v1单敌算例仅作历史对照；不能据此认定当前所有101001/多人报告仍使用v2。当前按实际配置RuleID与报告ruleVersion/formatVersion读取，v3多人及固定最小编队的已批准差异见能力交付。模型和血条以本场角色及开场属性为准，旧报告播放不查当前波次重算生命上限。三路结束后校验有效场次，再提交收据、最近战报与通关集合；保留旧档已通关/已领奖状态。具体旧版复现见[战斗接入交接](../../../tools/first-battle/HANDOFF.md)。
