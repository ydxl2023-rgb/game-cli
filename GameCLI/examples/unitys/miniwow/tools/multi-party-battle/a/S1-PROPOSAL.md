# A S1 proposal (awaiting M freeze)

2026-12-04. S1 frozen by M; MW-059 implementation now proceeds in isolation. MW-063 remains research-only. Isolation worktree D:/sv_client/miniwow-mw-a/GameCLI/examples/unitys/miniwow; original ignored research read-only from primary. A owns only tools/multi-party-battle/a in primary.

## Minimum shared contracts

- Hero ownership: existing HeroCollectionEntity + RecruitSave.heroes, unique config keys125/129/133/139; battle instance IDs allocated per frozen field. No new global hero list.
- Recruit transaction: keep HomeVillageEntity.Snapshot -> RecruitEntity validates and mutates detached save -> Commit once. Add explicit per-operation identity/receipt and pending committed result identity for retries. New legal click gets new identity only after pending acknowledgement; duplicate/stale request token never charges. A proposes DTO fields in RecruitSave (defined RecruitEntity.cs) but M alone merges aggregate-save path. User approved fixed[143,127,139] equal20 weights; duplicate uses source TranslateChip10; no pool/level refresh. Local LCG state and rule version are explicit product choices, not original server claims.
- Free/story rules remain existing receipts. Repeat availability keyed source first-call prerequisite/feature, not current tracked task status nor completed60219. Count is absolute long and checked increment, never reset on chapter open.
- Result acknowledgement clears presentation pending only; resource/hero/count already committed. Close page before draw cancels transient selection only. Close/restart after draw restores pending result; animation skip only reveals existing result. Explicit source-style return from result to main view required for repeated calls.
- Multi-member formation: B owns FightReport/FightLane/FightResolver migration and all consumers; A consumes a frozen ordered lane/members participant contract. Prefer members collection with old hero migration, stable instanceId, modelId, lane/slot in same snapshot. M alone persists selected deployment IDs/lane slots in HomeVillageSave. Start freezes roster/attributes once; edits validate uniqueness, ownership, HP/status, capacity4 at level1, per-lane5 and party actions.
- Draft cancel never commits persistent formation. Gather/start boundary must remain existing attempt ownership, no pass/reward at gather. Cross-lane/same-lane reorder follows identity, not reconstruction by config that loses equipment/HP.
- B062 supplies equipment-derived stats from actual owner instances; A063 counts distinct equipped heroes vs occupied equipment slots/types, without copying attributes/cache.

## File ownership request

|Owner|Files / scope|
|---|---|
|A MW059|Recruit/RecruitEntity.cs; Recruit/RecruitSystem.cs; Recruit/UI/UIRecruitCall.cs; Recruit/VM/VMRecruitCall.cs only if required; RecruitCallingView.cs only if pool presentation must generalize|
|A MW063 (after R signs059/062)|BattleDeploymentEntity.cs; new scoped formation Entity/UI/VM after M allocates exact list; shared UIBattleEntry.cs requires single owner coordination with B|
|B|FightReport.cs, FightRuleSnapshot.cs, FightResolver implementation, FightRuntime and battle playback; BattleEntryEntity.cs / BattleEntrySystem.cs unless M allocates narrow A patches|
|M only|HomeVillageEntity.cs, HeroCollectionEntity.cs, HomeEntity and shared events/registration; Excel source merges/export; all prefab/metadata/imports/meta/resource maps; task DB and candidate manifests|

A will give smallest shared hunks against main baseline, never whole-file overwrites. No Unity or analyzer shared build execution by A. Tests that need Unity run via M and then independently R.

## Configuration requests (M only; no writes yet)

- Retain original first source row/cost/result. New product repeat policy source sheet requires separate numeric rule ID plus explicit policy version, supported candidates, weight/remaining-state contract, duplicate chipID/amount, and prerequisite. User approval was relayed by M on2026-12-04; exact source rows are in source-rules.json.
- RecruitResult already has127/139/143 with star-up metadata; add RepeatWeight(int)=20, DuplicateFragments(int)=10 and original ChipIconPath(string) for all three. FightModel currently lacks all three including139; B/M must add source-backed battle inputs. BlacksmithHero/FightModel/RecruitHero must consistently cover any new result, including legal entity/stat/model/portrait/spine dependencies. Restricting to source139 duplicate avoids new art but fails generic candidate semantics unless explicitly accepted.
- Deployment configuration: village-level1 capacity4, three lanes, original max5/team. Future level2/3 remains out of scope and locked; no silent upgrade. Text feedback in propCommonText only, M exports.

## Representative self-check and independent handoff plan

1. Source normal cost81001x1; exact balance2, two new accepted transactions with explicit result acknowledgements. Expect inventory0/count+2, no duplicate ownership; same token replay does not change state. Then insufficient third request leaves all hashes/state unchanged.
2. New hero vs owned hero result; unique owner and correct newHero/fragment receipt; repeat two result actions count separately. Fixed-pool weights20 each; all three duplicated heroes grant10 of their own ChipID. Save/restart pending result and postack compare exact result and balances; free receive leaves regularCount unchanged.
3. MW063 future tests: four legal heroes [125,129,133,139] in2/1/1, swap unequal HP/equipment same lane/cross lane; duplicate identity, fifth-deployment, sixth per-lane, unavailable/away/healing/dead reject atomically; cancel draft preserves saved formation; old singlehero report migrates without changing reward receipts.
4. A delivers raw source/self-check inputs plus minimal patches; M freezes hash manifest; R performs R01-R06 then capacity/identity/UI checks on actual final candidate. No task marked done by A, no UI pass from source extraction or compile.
