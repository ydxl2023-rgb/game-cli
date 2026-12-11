# Source entrance phase and private animation mix correction

2026-12-02. Development complete for this increment; final16 independent Unity review is pending. Final15's independently passed Boss-death/skill-label scope is preserved in its frozen report (SHA dd370005241b30cd03a3fddc5f334345f89d7733835d15ddcefc156687d30a17). This later working tree is a separate version and does not inherit a whole-goal approval.

## Actual source → implementation → adapter

* GroupBattleController.CreateMonster selects BattleGroupBossEntity; Monster.Init sets default mix0 and battle_idle; Boss.Init adds birth→battle_idle0.1. MoveToNextRoom joins Boss.Birth, which hides only the renderer for1battle second, shows and runs native birth then idle. BattleLaneView now keeps the entrance owner and delay on its existing room clock, starts hidden in battle_idle, reveals once, and plays the recovered0.6second birth. It does not use a detached callback. The existing Boss-death timer remains a distinct owner and branch.
* Source MoveToNextRoom moves for1.5seconds in parallel with hidden1+queried birth length, then appends0.5. Current room hold is therefore0.5+max(0,1+birthLength−1.5)=0.6 for the recovered Boss; normal later rooms use0.5. First entry stays2walk+1hold. These phase gates use the existing Tick adapter and retain frame residuals; room distance, transform hierarchy and team layout are still separately incomplete.
* Source WalkInMap calls both teams' Move, causing run/idle for each. Later MoveToNextRoom gives only heroes MoveInTeam and translates enemyTeam directly. New ordinary enemies therefore retain their Init battle_idle through later movement. Current code selects first-wave enemy run versus later enemy battle_idle, and only first-wave arrival restarts enemy idle. Boss's queued birth is not overwritten by the generic arrival branch.
* BattleHeroEntity.Init has default0 and four actual mixes: run→battle_idle0.2, jump→battle_idle0.2, death→battle_idle0.3, battle_idle→jump0.2. Current battle actors now receive a new per-instance AnimationStateData before any playback; heroes get all four pairs, Bosses add birth→idle0.1. This preserves the same AnimationState and listeners. Target AnimationState.Data setter, SetMix overloads, AddAnimation queue and SkeletonDataAsset cached state data were actually read. Modifying the asset's cached data would affect town/other instances, so source per-character behavior is implemented without mutating that cache.
* Native AddAnimation(delay0) deducts the mix duration from TrackComplete. Thus Boss track0 becomes idle around birth0.5 while MixingFrom keeps the birth pose through the0.1overlap. The source duration wait is still0.6; the old track0's last sample near0.5 is not evidence that birth has lost0.1seconds. Actual overlapping tracks are now recorded explicitly.
* UIGroupBattleCom.ToNextFight uses a UI GTween delay1.5 for the large HUD; UIGroupBattleMainView's detail hide uses UI4seconds. FightRuntime now passes raw UI delta to Passage.UpdateRoom rather than delta×battle speed. Birth/action playback still scales with local speed. The source x2label corresponds to multiplier1.5 (speeds1/1.5/3); existing local v2 integer2 is a disclosed product difference, not equivalent device timing.

Verified Studio binding and ProjectSettings identity matched the explicit miniwow client before writes. Shared development/battle/Actor/Widget/source-study instructions and actual target methods were read. Development source index remains stale and was not blindly refreshed. Only C# was changed for this increment; no serialized prefab/asset YAML was edited. Native UI/geometry inputs were decoded offline into this directory.

## Development recordings and actual version boundaries

| Case | Raw frames / seconds | Coverage |
|---|---|---|
| dev-native-entrance-1x |1449 /78.72622| New Birth/room hold/UI clock, complete strong65/58/44, return19000/manual19400/repeat, Console0. Before final private mix/hero mix and later-enemy idle corrections. |
| dev-native-entrance-2x |1090 /56.92497| Same phase version at actual local2; complete strong/manual/repeat/Console0. Also before final mix/idle correction. |
| dev-native-entrance-birth-boundary |1444 /74.72614| Actual1x hidden Boss close, real new gather/three rooms, no old objects or effects/early submission; repeat during visible birth, then another actual fresh attempt. No completed battle is claimed for these deliberately closed attempts. Before final mix/idle correction. |
| dev-native-entrance-weak |1092 /59.6501| Actual weak0/0/44, unpassed/unclaimed19000, real retry/reentry, active/pending number close, retired completion twice, current new attempt retained, cleanup and Console0. Before final mix/idle correction. |
| dev-native-entrance-2x-instance-mix |1030 /57.56257| Final current private mix/Hero4/Boss1 and later-enemy idle version. Complete strong65/58/44, return19000/manual19400/repeat, Console0. Actual24actor instances never use shared asset mix data; run→idle0.2is observed on all3heroes, and9Boss birth→idle0.1MixingFrom observations are retained. |

These final-version distinctions matter: the first four cases do not falsely demonstrate runtime coverage after the last mix/idle changes. Independent final16 must rerun final1x/2x, weak and interruption/owner gates on the frozen version. The final current2x raw ZIP SHA is ed56609e44301309cffd70abd6407d78cc5a7a13fef55fd4fdac5095f4b49d92; each other summary contains its own original ZIP hash. All raw GPU frames/timestamps and separate actual1080PNGs remain, alongside viewing MP4s produced with original timestamps and only a vertical flip.

Measured source-phase bounds, without claiming frame identity:

* Earlier1x: hidden→reveal1.0071–1.0135UI seconds; entrance→first attack2.1171–2.1775; HUD1.4811–1.4970.
* Final2x: hidden→reveal0.5012–0.5149UI seconds; entrance→first attack1.0906–1.1432 versus nominal1.05; HUD1.4915–1.5053. One long sample retains last track0 birthTime0.6569; actual overlapping tracks remain available. It is not replaced by the nominal0.5queue estimate.
* compare_entrance.py declares explicit tolerances0.09UI seconds for reveal/HUD and0.12for the first action and saves actual nonzero residuals. These are source ordering/time bounds, not original-video-pixel acceptance. Existing per-phase Tick returns and actual long-frame scheduling remain disclosed.

Current code-instance-mix.json and architecture-instance-mix.json pass; compile-instance-mix.json completes and the final real route has Console0. The independent source-only preaudit seals26actual source/asset/timing inputs and supports the inspected contracts; it did not operate Unity and cannot substitute for final runtime acceptance.

## Retained failures and protection

The first new runner read dispatch state immediately after EnterGame and reached an uninitialized actor; its raw10frames/CLI are preserved in dev-native-entrance-1x-startup-probe-failed. A second runner reused a720-only screenshot helper after explicitly selecting1080, so its expected-size assertion failed;403rawframes/CLI are in dev-native-entrance-1x-screenshot-probe-failed. The runner now waits for startup and uses native1080capture. Both failed runs executed finallyRestore/stop/external d4b verification; neither is a passing gameplay result.

One static output attempt reused an existing --output filename and the CLI rejected EEXIST. It was not used as fresh verification: new unique code/architecture revision2 and instance-mix outputs were checked explicitly. Older outputs retain their actual scope. The offline Spine geometry reader also retains three pre-existing CA2022 Stream.Read warnings, not a zero-warning claim.

All five successful development runs finally restored the exact backup fingerprint, stopped/polled Play=false and externally verified the current d4b immutable archives against SHA53322bb25d81684f2500ad55692834724f3941ca84f58793d1dc601923cc0635. Original49841account remains unrecovered. A final fresh external guard is saved separately at handoff. No full Editor exit occurred; the Editor remains visible. Full exit/reopen verification remains deferred until delivery is actually ready.

## Remaining full-goal work

Warning still retains its previous manual0.25seek/2500width fitting; original Boss HUD0.25alpha transition is decoded but not yet restored. Source team columns/model proportions/room distance and native projected health/morale/elite/shield/buff UI are incomplete. A new source review also proves the current wave celebration requests nonexistent `win`; source uses delayed jump then FlyCoin. That full phase must be repaired with its actual ownership, not presented as already restored by the newly installed jump/idle mix.

Complete attacks/skills/VFX, original shader/external animator/CurveSampler body boundaries, full buff lifecycle, final whole-video comparison and the remaining account/protection obligations are still open. This increment advances recoverable source mechanisms and must not be called complete visual identity or whole-goal acceptance.
