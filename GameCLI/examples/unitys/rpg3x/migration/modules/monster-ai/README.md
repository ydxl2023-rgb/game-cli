# Monster AI migration

Status: self-tested (2026-12-09). Real Unity acceptance returned PASS ALL.

## Source and mapping

Read-only source: `D:/Works/rpg3x/master/v0/programmer/code/Scripts/Game/AI/XAIActor.lua`, `XAIInput.lua`, `XAIEnemy.lua`, `XAIPastor.lua`, `Game/Fight/XMoveShape.lua`, `XUnitShape.lua`, and `Game/Entity/XSkillEntity.lua`.

- Old enemy and pastor subclasses both inherit the general actor AI without separate decisions.
- Old Think/Idle/Pursuing/Attack become observable behavior tree branches: blocked, casting, combat selection, in-range cast, chase.
- Old skill availability excludes passive/cooling skills. Original character Skills lists define the initial monster loadout.
- Old target rules come from SkillAttr.Target; Patient selects injured allies by current HP.
- Old animation-state gating is replaced by logical SkillExecution state. DisplayWorld never determines hit timing.
- Old NavMesh calls are replaced by the existing fixed-point grid PathfinderService.

Configuration sources remain propCharacter, propSkill, propSkillAttr, propAI and existing timeline/presentation resources. No Lua runtime is imported. Character.AI explicitly selects a configured row; blank or zero selects the smallest configured AI ID. ThinkTime[0] supplies the pursuit repath interval, with a minimum of 0.2 seconds; it does not throttle all tree decisions. This is not the old hardcoded random 1–2 second idle delay.

## Current implementation

`Systems/Fight/Battle/MonsterBehavior.cs` describes a real tree with individual condition/action nodes and exposes a capability catalog. Each monster owns an independent `AIInput -> BehaviorAIAgent -> IBehaviorTree` execution instance. Death/control restrictions preempt combat; casting waits on the logic execution, and interruption aborts pursuit.

`Systems/World/Home/HomeVirtualWorld.AI.cs` binds selection, movement and casting to the Home logic world. World-owned actor control records track target, selected skill, navigation and skill event subscriptions. Actor itself does not retain VirtualWorld. Skill effects are associated with their caster and execution; concurrent monster executions cannot use a single primary-player callback context.

`WorldEventConfiguration.BuildSpawnGroups` prepares detached level-one monster skills from original character Skills and each preloaded character's weapon-specific timeline. It includes ranges, Target, Priority, CheckType, Angle, CheckCount, effect stages, damage percentage and flat-value expression. Each actor receives its own ActorSkill copy, including cooldown state. `HomeDisplayWorld.GetMonsterTemplate` supplies prepared presentation metadata at initialization only.

The five initial professions remain warrior, mage, priest, rogue and hunter. Monster attributes/equipment remain sourced from the migrated character definitions. Monster effects do not overwrite the primary player's skill-level effect configuration.

## Intentional differences and limits

- Selection uses Priority descending, configured cooldown ascending, then skill ID. Old general selection only used cooldown; its separate Priority method was not called. Stable actor IDs resolve equal target scores.
- Current Home monsters are invasion actors: they seek living enemies instead of implementing the old dungeon alert, companion follow, or return-home branches. DetectionRadius, FollowRadius and PursuitDuration are not all implemented merely because those columns exist.
- Initial target handling covers self, current/enemy selection, nearest/farthest, friend, patient and all through the implemented binding. Dedicated NPC/Boss filters and threat-table behavior are not complete generalized support.
- Direct melee/heal hit routing uses logic hit frames. Target checks and fan/sector/radial checks cover initial loadouts. Triangle, rectangle and annular authored geometry need dedicated implementation before claiming equivalence.
- Bullet/Check effects own delayed hit delivery; direct-hit routing must not also apply their damage at launch.
- Existing checkpoint persists surviving monster identities, HP and poses, and restores AI/skills on load. It does not persist in-flight skills, cooldown progress, buffs, projectiles or behavior node continuation. It is not a full mid-combat lockstep snapshot.
- This is a first Home combat slice, not a full invasion campaign, aggro system, death/reward loop, general-purpose boss AI or multiplayer validation.

## Inspection and verification

Executable tree source: `client/Assets/Scripts/Systems/Fight/Battle/MonsterBehavior.cs`, `CreateDefinition()` and `CreateService()`.

Exported inspection copy: `runs/20261209-monster-ai/MonsterCombat.behavior.json`. The JSON includes node positions and connections for the existing behavior visual editor; the runtime currently creates its definition from code, so editing this exported copy alone does not change gameplay. Custom leaves require the MonsterBehavior capability catalog when validating/importing with tooling.

Evidence directory: `runs/20261209-monster-ai/`. The root integrator owns Unity execution and final results. Acceptance covers natural 06:30 spawning, independent inputs/skills, chase, all five professions, actual player damage, healer/direct-hit behavior, pause, disable, death interruption, teardown and SQL restart. Core tests and CodeVerify are separate evidence and cannot replace visible Unity combat verification. No Player build or network determinism test is claimed.


## Completed acceptance

Root-owned real Unity verification returned PASS ALL (`unity-result.txt`): natural spawning, five isolated profession damage cases including melee, priest healing, pause, disable, death interruption, repeated occupied spawn points, teardown and SQL restart restoring AI. `console.json` records zero errors; `Combat.png` was visually inspected. Fourteen pure-core checks passed. CodeVerify and architecture evidence live beside the runtime report; final official code verification is owned by the integrator.

The legacy distortion GrabPass caused URP errors. Transient effects now clone their distortion materials privately and use a URP opaque-texture sampling shader. Home camera requests the color texture. Original shader/material assets are unchanged and cloned materials are destroyed with the effects. Normal-map distortion, particle alpha and distance attenuation are retained; old depth soft-particle fading is not reproduced. The extra camera color copy has not been benchmarked.

No MP consumption, generalized boss targeting, full death/reward/removal/respawn loop, Player build or networking acceptance is claimed. Cooldowns and active skills/buffs/projectiles reset when restored; saved actor identities, poses and HP are restored with fresh AI.

## Home 入侵仇恨

每只入侵怪首次受到英雄有效伤害后，在自身 MonsterControl 中记录各英雄累计造成的实际生命损失。未命中、闪避、完全吸收、治疗不产生仇恨。旧版全局 Hatred 属性保留给公式使用，不参与此排序。

行为树优先攻击索敌范围内累计伤害最高的存活英雄，同值时选较小的 actorId。追击途中可切换，已起手的技能执行完再选。英雄失效、退出索敌范围或转入远征后，在下一次评估时移除记录。无有效记录时优先攻打水井。读档或当前目标被毁时，优先选择水井，其次按水井中心到存活建筑边界的距离、建筑 ID 排序并重建共享流场。全部建筑被毁时，新入侵者仍向水井遗址集结，沿途按索敌半径接敌。仇恨属于本次战斗的临时状态，不写入存档，重登后重新累计。

在 tools/home-navigation/WellProbe.cs 中验证双英雄排序和实战反击。

## Home 英雄救援

敌方攻击造成实际扣血且受击者存活时，村内存活且开启救援的巡逻英雄响应。远征成员、受击者本人不响应，主角保留玩家控制。

1. 主角受击，全村支援。
2. 招募英雄受击，按支援者到受击者的水平直线距离判断，默认 20 个 Unity 单位以内，含边界。
3. 已解锁且属于巡逻点的建筑受击，全村支援。

高优先级可以抢占，已起手的技能正常结束。同级保留原攻击者，重复有效命中会刷新警报。救援可以超出普通索敌范围，远距离每秒检查一次追踪路线。警报超时、攻击者或受保护者死亡后恢复正常索敌，无敌人时继续巡逻。

在 config/propAI.xlsx 中按支援者的 AI 配置调整 AssistEnable（1 开启，0 关闭）、AssistRadius（队友救援半径）和 AssistDuration（默认 10 秒，按战斗逻辑帧计时）。
