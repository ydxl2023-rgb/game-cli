# Formal legacy damage migration

Status: self-tested (2026-12-10). Real Unity acceptance returned PASS ALL with zero Console errors.

## Source and effective rules

Read-only sources: `programmer/code/Scripts/Game/Entity/XUnitEntity.lua` (`InitProps`, property callbacks, `AddDamage`, `CaclShield`), `XHeroEntity.lua` (`SyncData`, `Wear`), `XSkillEntity.lua` (passive registration), and `Game/Fight/XMoveShape.lua` / `XUnitShape.lua` (attack frames and confirmed hits) under `D:/Works/rpg3x/master/v0`.

The existing migrated Character, Attr, AttrFactor, Skill and SkillAttr tables remain authoritative. No monster difficulty multiplier is invented. Character.AttrFactor was previously omitted: level-one warrior 21001 changes from HP283 / Attack50 to HP40.6 / Attack5.2 / Defense2.4. Hero10001 remains HP283 / Attack50 / Defense18 before stored equipment and talents.

`BattleDamage.Apply` is pure fixed-point logic shared by player attacks, AI attacks, projectile impacts, area effects and healing. Resolution order:

1. Hit roll, then dodge roll (inclusive 0..10000 samples, original comparison boundaries).
2. `ceil(max(attack-defense, attack*5/100) * (100+increase-mitigation)/100)`.
3. Critical doubles; otherwise a separate critical-strike roll quadruples.
4. A successful block requires shield equipment; `max(1, floor(value*9/10))`.
5. `floor(value*(100+skill.DamageRate)/100) + skill.Value`.
6. Receiver Damage/Heal addition uses the original integer random interval.
7. Damage adds hatred before shield absorption, changes HP, gains damage-to-MP if alive, and records the killer on death. Healing caps at MaxHp.

NoHit/Dodge do not run confirmed-hit effects. Normal/Bullet dispatch is exported from the original animation frame object, rather than inferred from effect names. FrameEffects precede direct Normal hits. A missing original attack-frame object is ignored as in the old receiver. Player and monster metadata use the same builder; player learned skills are installed when Home starts.

## Deliberate adaptations and source defects

- Damage randomness is owned by the logical world and checkpointed in schema8. The LCG and inclusive ranges are retained; the stream organization is deterministic for the new simulation, not a bit-for-bit replay of old per-entity/global Lua random streams.
- Fixed-point arithmetic replaces Lua floating point; percentage multiplication precedes division to avoid avoidable rounding at integer boundaries.
- The old damage function never consumed event.rate and computed elementalDamage without adding it. Those values are not newly activated. SuckHp/SuckMp/Thorns have definitions but no effective old damage application found in the audited chain.
- The old skill-value expression used an undefined caster variable. The new evaluator receives the actual attacker. All 293 current SkillAttr Value entries are empty; expression evaluation currently occurs before probability rolls and must be delayed if future expressions acquire side effects.
- The old Wit factor callback wrote defense by mistake. The new implementation applies the MP coefficient to MP.
- Hero installation restores stored item main/core/vice modifiers and learned talent Attr contributions. Default visual equipment is not granted new random attributes. Repeated loading rebuilds from base rather than stacking contributions.
- Old passive HP/MP ratios are 0..1; authored thresholds are preserved, not silently normalized. Learned passive conditions and cooldowns execute in logic.

## Evidence and limits

Evidence directory: `runs/20261210-damage`. Core damage, real entity/config attributes, timeline dispatch, passive conditions and SQL schema7-to8 upgrade tests passed. The final isolated-profile Unity run covers actual Login UI, player hit frames, enemy attacks, arrows, building death, SQL reopen and server restart. It recorded player skill damage52 and monster blocked damage1 using the original attributes. The probe increases duel HP only after recording original values, disables scheduled extra waves for isolation, and retains earlier failed diagnostic runs. Code and architecture verification passed; existing review-only warnings retain their original meaning.

Existing monster saves are capped at the restored MaxHp so the previous incorrect multiplier cannot leave HP above the corrected limit. The original HP fraction cannot be reconstructed because older checkpoints did not store MaxHp.

Runtime testing exposed a projectile slab-intersection overflow: fixed-point interpolation produced tiny X displacements while an arrow travelled along Z inside a building's X extent. Dividing distant X boundaries by that tiny displacement overflowed and rejected the valid hit. Slab clipping now checks endpoint containment/rejection first and divides only boundaries actually crossed by the segment. A regression uses the exact Home coordinates, alongside the existing projectile/area suite.

This is not a full mid-combat save: existing checkpoints still do not persist skill execution, cooldowns, buffs or flying projectiles. Player build, network lockstep, resurrection and overall invasion balance are not claimed by these tests. Existing skill MP costs and five-second natural recovery remain outside this damage slice. HP/MP passive notifications currently cover this damage pipeline; generic Attr/BUFF resource changes are not yet unified notifications.
