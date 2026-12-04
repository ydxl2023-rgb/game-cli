# Independent acceptance preparation

Prepared 2026-12-02 by `/root/acceptance`, distinct from implementation. This is a plan, not a passing report. No Unity, Registry, ADB or gameplay script has been executed by this reviewer. No delivery files have been modified. Root retains exclusive Unity ownership until explicit frozen handoff.

## Current version and safety

- Starting repository commit observed: `05fd1f5f`. Freeze the actual delivered files after repairs; do not reuse the final19 3048-file manifest as the current version.
- Current battle generation is format 4. `tools/first-battle/reliability/README.md` supersedes final19 on resource failure, snapshot ownership and frozen rewards, but provides independent source/evidence review rather than independent live acceptance.
- Unified portrait UI uses 1080x1920 Width scaling, supported through 1080x2400. Legacy final19 runners force 1080x2400 and compare old geometry; current short-screen gameplay and controls must be tested.
- Parent reports current native user-state backup in progress. Protect this current state, never restore historical d4b or missing 49841 merely because an old runner expects those fingerprints. Historical account loss remains a separate recorded limitation.
- Before each protected round, record the newly supplied immutable native archive SHA and mirror agreement. Record typed logical key presence/values at Login. After round restore, compare logical values, stop Play and wait for both Play flags false, then compare native values. Preserve failed output and stop dependent work on a mismatch.
- Do not invoke a mutating action again after timeout/unknown response. The old reliability CLI helper retries missing run responses; new independent code should only retry an explicit unauthorized response known to precede execution, and use status reads to resolve a transition.
- `MiniwowFirstBattleProbe.Backup` uses CreateNew and unique archives; retain this behavior. `Restore` pauses and restores typed keys, but only covers three business values and does not establish native equality by itself.
- `MiniwowPrebattleProbe.PrepareReplay(path)` is the usable new-player start at Login: it rejects an existing HomeRuntime/checkpoint and clears all three confirmed business keys. Preserve its unique checkpoint before clearing. `RestoreUser(path)` requires returning to Login, but does not compare afterward; acceptance must add verification.
- Unsafe old entry points: `opening/verify-play.ps1` resets keys without finally and omits village; old `MiniwowOpeningProbe.ResetLocalSave` clears legacy and current keys. `MiniwowHospitalProbe.SaveCheckpoint` overwrites its fixed checkpoint. `MiniwowVillageProbe/InnProbe/RecruitProbe.PrepareReplay` stage mid-chapter fixtures and are not evidence of a natural 18-step run.

## MW-024 current mandatory matrix

| Case | Evidence required |
| --- | --- |
| World markers in town/gather/return | Built hospital native title, patient count and stored revenue use actual entity state and decoded original mount/style; count zero remains valid; revenue zero hidden and positive revenue shown. Input-disabled gathering keeps passive markers and blocks entrance hit tests. Hide on map/interior; restore on return. |
| Current natural strong battle 1x/2x | Map/select/gather/depart through actual hit-tested controls, three model/instance mappings, ordered action/effect/target observations, v2 65/58/44, no early persisted victory, return before manual 400 claim and duplicate claim unchanged. |
| Weak/retry | 0/0/44, unpassed, no first-clear whistles, unchanged gold, real retry and cleanup. |
| Formation ownership | Swap unequal-health participants; mutate source formation afterward; missing, duplicate, unowned and healing participants rejected; models/HP/actions/results retain identities. |
| Effects and playback | Explicit two effects: damage two targets then heal one, at both speeds. Long animation and room transition. Frozen maxima and playback when current FightPlay/FightModel/FightRule RAM data changes. |
| Report/reward ownership | Mutate external report and completed notification; private report persists. Missing frozen reward fails atomically. Format4 report uses frozen reward even after current rule change; repeat clear has zero reward. |
| A/B/late-A plus actual re-login | Complete A/B, late A rejected, save archive B, actual Login/Home recreation, B retained with two receipts, late A still rejected, manual claim once. |
| Old saves/reports | Real legacy flat save and retained format3 inputs via explicit compatibility boundary; original passed stages, receipts and claimed balance preserved. Format3 timing capture is current-config import, not recovered historical timing. |
| Failure/reentry | Real no-callback UIFight load, not only OnOpened(null). Immediate reentry, delayed callbacks and active small/Boss tween cancellation. Cover native clear/jump/exit/hidden/birth close phases where still applicable. |
| Viewports and assets | Real 1920 and 2400 gameplay; 2160/2340 and simulated safe areas on touched controls. Original ratios, overlays and projected bars; no cropped third lane or return button. Native authoring repeated against a new frozen manifest; apply current layout postprocessing if authoring requires it. |
| Static and cleanup | Current full-project verify code + architecture, Unity compile, normal Console zero, separately expected injected errors, stopped Runtime/rooms/scenes and restored cameras/input, exact user-save restoration. |

Existing reusable tools: `reliability/verify.py` orchestration and `MiniwowBattleReliabilityProbe`, `MiniwowBattleSessionProbe`, `MiniwowFirstBattleProbe`, `MiniwowBattleVisualCapture`, `MiniwowHospitalProbe.ClickButton`, `MiniwowTaskGuideProbe.ClickGuide`, current retained independent RoomFlow/HitAudit/EffectOwner observer source. Old independent19 runners have hardcoded manifest, native d4b archive and 2400 geometry; adapt to a new run directory and current manifest, preserving historical files. Observer DLLs must be rebuilt against current types before use if source/hash changed.

## MW-015 and MW-025 natural run

The TaskChapterConfig first chapter contains the following actual authored order. Only initial isolated-new-player key clearing is allowed; no Prepare midchapter, injected task completion, reward assignment, forced video-finished event, transform teleport, deadline reduction or direct inventory edit during the natural route.

| Step | Task | Actual control route and observations |
| --- | --- | --- |
| 1 | 60001 | ClickStart; opening video natural finish or explicit skip confirmation; dialogue; real joystick adapter WalkToWater; RescueClick navigates; dialogue; TaskClick claims. Observe water10, carrying animation and final auction model. |
| 2 | 60002 | Task guide/ResourceClick water navigation; RescueClick hotel5; dialogue; RescueClick hospital5; TaskClick claims. Preserve remaining water across interruption. |
| 3 | 60003 | TaskClick/guide to hospital; ClearClick construction; ClearClick rescue; observe real completion and original auto-claim policy. |
| 4 | 60004 | Authored dialogue/obtained-page control; hero125 appears in ownership once; acknowledge before claim. Initial source example used ContinueClick; verify current active widget control rather than assuming it still exists. |
| 5 | 60101 | TaskClick starts Navigate60018; actual EnterClick/RepairClick, resource flight and construction; claim only after built. |
| 6 | 60102 | TaskClick Navigate60019; Shop Select/Buy controls for item77001; purchase confirmation; TaskClick claims. `MiniwowShopProbe.ClickOffer(77001)` resolves and raycasts actual offer. |
| 7 | 60103 | TaskClick Navigate60018; actual CraftClick/material control; stock decreases and77101 increases; claim. |
| 8 | 60104 | TaskClick Navigate60018, actual patient arrival and normal treatment deadline; claim after observation. Hero gold, medicine, health and hospital revenue reconcile. |
| 9 | 60105 | Wait for actual leave-village/Traveling/Executing/Returning state and event-type4 count; click original map return if open; TaskClick claims. Opening exploration page alone never completes task. |
| 10 | 60106 | TaskClick Navigate60021; actual brother dialogue (ContinueClick or original skip); TaskClick claims one83010. |
| 11 | 60112 | TaskClick Navigate60004; actual dialogue accepts one whistle debit; original movie must actually finish (pendingHorn survives interruption), then claim. |
| 12 | 60113 | Real actor129 arrival; registered receive/guide target, dialogue/obtained acknowledgement; verify ownership once and claim. |
| 13 | 60114 | Same for133. Free acceptance must not increment paid regular recruitment count. |
| 14 | 60107 | TaskClick Navigate60017; RepairClick, first-level costs and model; ClaimClick or return-and-TaskClick. |
| 15 | 60108 | TaskClick Navigate60019; actual fish77011 offer/confirmation; claim. |
| 16 | 60109 | TaskClick Navigate60017; CraftClick/material control creates77111 after actual configured presentation; claim. |
| 17 | 60110 | RestClick schedules meal, food and hero gold debited once; close/relogin does not re-debit; energy restored at real deadline and task claimed. |
| 18 | 60111 | TaskClick then registered Main/MainPage/ExploreBtn; StageClick→SelectClick→GatherClick→DepartClick; real combat→ContinueClick return; TaskClick manual400; repeat no increment. |

Use `MiniwowPrebattleProbe.Click` / `MiniwowHospitalProbe.Click` / `MiniwowTaskGuideProbe.ClickGuide` for raycast-verified controls. `MiniwowOpeningProbe.Click` directly calls Button.onClick; its success alone is not proof that a player can hit the control. Readonly snapshots: Prebattle, Village, Hospital, Explore, Recruit, Inn, BattleSession. Capture real raw frames rather than cached CLI startup screenshots. Inspect current control names and ambiguity at runtime and retain every failed attempt.

For each step retain tracked task/status/progress, task receipt set, village receipt set, items, heroes/HP/hero gold, building levels and service deadlines before/after. Compute expected deltas from the actual Excel source/export. Snapshot before claim, after claim, after duplicate and after re-login. For MW-015 interrupt at video, carrying first/second water, hospital clear, rescue and hero acknowledgement; resume the same natural save. For MW-025 additionally interrupt treatment, explore, paid horn movie, meal and post-victory/preclaim. Preserve separate flow-state archive before any supplementary isolated battle fixture.

Recruitment claim policy must be read from actual RecruitStepConfig:60106 AutoClaim0;60112/60113/60114 AutoClaim1. The independent runner now records that source mode, waits for the automatic Claimed receipt/next task for those three, and never demands a stable Completed state or clicks a manual claim for them. Hospital60104 completion may occur with its interior still visible; click its actual ClaimClick or close it before using the real Home task bar. The final chapter2 transition is permitted; second-chapter gameplay is excluded.

Potential transition defect: current TaskSystem.OnClaim saves and posts TaskClaimed/TaskChanged, and the source search finds no production sender for TaskChapterRequested. The current explicit OpenChapter operation exists but is not a player-facing natural transition. MW-025 requires naturally entering chapter2 after claiming all18; repair the chapter boundary while leaving MW-026 gameplay unimplemented, or report incomplete. Do not force chapter2 from a probe and call this accepted.

## MW-017 functional scope

Current BuildingEntity.IsAvailable evaluates configured feature conditions: hospital1010 requires claimed60004; inn1009 requires claimed60101. BattleEntryEntity.Check uses BattleEntry.RequiredTaskID60101 and an owned hero. Existing Home entry `visible` and `unlocked` are static presentation config. Do not impose60110 as the original map unlock.

Verify condition provenance and computed outcomes immediately before/after each receipt; completed-but-unclaimed must remain closed; restart reproduces results. Check UI visibility and interactivity independently, actual direct intentions cannot bypass locked conditions, and delayed page opens cannot reappear after closing. Missing/unsupported conditions fail clearly. Future features stay explicitly unavailable/pending without copied business systems or fictitious success.

Function/Home template skills provide contract examples, not a requirement to install the full SV Function service or all64 SV Home entries. Verify the product-specific first-chapter mechanism and record which advanced switch/level/time-window template cases are not applicable to the delivered product scope.

## Handoff required before execution

Root supplies the frozen current candidate manifest/SHA, changed scope, passing development compile/static evidence, immutable current native archive and mirror/SHA, safe typed backup/fingerprint, accepted isolation/restore procedure and explicit Unity ownership. Reviewer makes no delivery edits; defects return to root. Report per case passed/failed/incomplete/not-applicable, with raw CLI, frame/state and exact start/end manifest/save checks. Chapter completion does not imply original server rules, full original-video equality or Android physical-device acceptance.
