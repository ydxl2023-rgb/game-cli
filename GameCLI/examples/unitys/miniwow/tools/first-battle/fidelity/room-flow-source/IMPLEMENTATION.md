# Native room flow correction — final17 development

Whole goal remains active. This increment restores source phase construction and native route transitions; it does not accept complete original-video identity.

## Source mechanism and local implementation

Actual original methods, native package fields, target DLL overloads, video atlases and their hashes are retained in SOURCE.md/source.json and independent-final17-room-flow/PREAUDIT.md. The source drift check remains stale; no reference baseline was refreshed. Studio binding and ProjectSettings identity were reverified before native authoring.

- BattleLaneView owns normal DOTween entrance/completion sequences and the hero health fade. FightRuntime retires each lane synchronously before closing its Widget or unloading the scene. Kill(false) prevents pending callbacks from completing; OnKill removes the corresponding native reference. No per-lane global ManualUpdate is used.
- WalkInMap's first travel is 5 units over 2 battle seconds, then 1 second hold. Next-room root movement is -5/1.5; original subgroups 1/2 move +1/+2 over the same interval. Enemy movement joins at time0, later ordinary enemies preserve their existing idle track, and the hero runs in place. Boss hidden1 plus native birth length joins that movement, followed by .5 hold.
- Original Celebrate uses jump, not an absent win clip. The report's post-action death boundary contributes .5; source clear wait is ordinary .2/Boss1.5, followed by actual jump duration and FlyCoin's .4+1 interval. The source onCelebrate event starts its UI .5 fade while the clear sequence is being constructed, before its clear wait; the combined local adapter places that fade after the preceding death wait.
- Final exit preserves the original construction order: fresh exitSequence.InsertCallback(.4, notify), then Append +12 movement/3 or loss interval1. Actual target InsertCallback extends the empty sequence to .4, so movement starts at .4, winning total3.4 and losing total1.4. OutcomeReady and IsFinished are separate. FightRuntime commits only after all actual lane exits finish; the former unconditional extra2.4 UI-second result hold is removed.
- Native route clips animate black shade0→.6/.5 and seal0→1/.25 starting at.5, using the original QuadOut channels. Boss HUD alpha0→1/.25 starts after the independent1.5UI-second gate. They sample on the UI clock and do not accelerate with local battle speed.
- Encounter buttons use the original single selected slot. An owning-page callback updates selection synchronously in StartWave before entry motion and clears on Close; the former polling update could leave the old slot selected for one frame.
- The native author updates both the visual template and the actual bound UIFight, preserving GUIDs through AssetDatabase/PrefabUtility. The template intentionally has no runtime BattlePassageView; runtime fields bind on the actual nested fight instance. Parallax wraps already baked meshes without applying original source transforms twice. Native progress loader geometry is derived from decoded list/item fields, and win/loss seal dimensions/center relations retain their fractional canvas values.

## Evidence and version boundaries

Native7channels were independently exported at1001points each, then compared to separately decoded original transitions:7007points, maximum alpha error2.267e-7. Native author repeated across11prefab/clip/meta files with0hash changes. Fresh final17 code/architecture and compiler outputs are retained in this directory; final outputs must be inspected, not inferred from older files.

Development recordings in ../acceptance/:

| Case | Version and actual coverage |
| --- | --- |
| dev-native-entrance-1x-native-room-flow-final17 | First implementation before exit-order correction.1521GPUframes. Strong65/58/44/manual400/repeat/Console0; retained as the earlier incorrect exit construction. |
| dev-native-entrance-1x-native-room-flow-final17-order | Corrected exit order, before early celebration health fade/synchronous progress.1520GPUframes. Strong/business passes do not promote its remaining UI timing defects. |
| dev-native-entrance-2x-native-room-flow-final17-order | Actual local2 after real control raycast, before health/progress corrections.1075GPUframes. First walk begins at1before the fade permits the speed control. |
| dev-native-entrance-1x-native-room-flow-final17-health | Correct health fade/exit; still6single-frame progress residuals.1478GPUframes/4167actor frames. source-flow-comparison records passed=false because progress remains wrong, even though native movement/alpha comparisons otherwise pass. Reviewer accidentally issued only disclosed read probes during this recording; no input, compile or delivery mutation occurred. Its exact CLI/time disclosure is in the independent PREAUDIT. |
| dev-native-room-flow-final17-boundaries | Before the final synchronous-progress-only correction.2774GPUframes/143.339508s. Real clear/jump/exit/hidden/birth closes, native tween activity true→false synchronously, all old room closed flags, real fresh selection/gather/depart each time, old production finish/close notifications twice and later wait preserve the fresh3rooms/19000/no receipts/no pass. |
| dev-native-entrance-1x-native-room-flow-final17-current | Correct synchronous progress, before synchronous Boss/over starts.1472GPUframes. ComparisonVersion1passes motion/alpha/progress, but did not test those UI starts. |
| dev-native-entrance-2x-native-room-flow-final17-current | Same pre-final UI-start version at local2.970GPUframes. |
| dev-native-entrance-1x-native-room-flow-final17-ui-events | Final synchronous UI notifications.1527GPUframes/4445actorframes;ComparisonVersion2passes9078progress samples, all6same-frame starts, all9model/encounter jump paths, native motion/durations/alpha. |
| dev-native-entrance-2x-native-room-flow-final17-ui-events | Same current candidate at local2.1070GPUframes/3049actorframes;ComparisonVersion2passes5157progress samples and all6same-frame starts. Initial first walk starts at1before the real speed raycast. |
| dev-native-room-flow-final17-weak | Current weak/retry and active/pending/late-callback regression:1139GPUframes/60.2970734s,0/0/44/unpassed/19000, actual retry, retired completion twice and fresh-room ownership, cleanup/Console0. Synthetic Showcase only checks number component display; it is not original combat input. |

All original GPU frames/timestamps/CLI and native1080PNGs remain retained; upright MP4s only flip raw capture orientation and preserve actual timestamps. New capture TSVs additionally retain actual game-frame and unscaled UI-time columns, permitting direct observer/frame joins. Source-flow comparison checks current strong motion, native sequence durations, selected progress and UI alpha; its documented standing/team/model geometry adapters prevent a claim of whole-video pixel identity.

Author-tool failures are preserved separately: first two attempted to bind a runtime component absent from the visual template; the next hit Unity's fake-null CanvasGroup wrapper. They were fixed before any Play run. All protected runs restore the archived current d4b fingerprint and verify it externally after Play=false. Original49841account remains unrecovered.

## Remaining differences

Original external DOTween/CustomAnimator/CurveSampler bodies and engine update phases are unavailable. Target source-call-order/native-overload semantics are recorded, without claiming recovery of those external implementations. Local v2 report lacks original coin/drop/status/level-up payload, so FlyCoin duration is retained without invented currency, drop VFX or level-ups. Original server response delay is unavailable; no replacement fixed delay is fabricated.

The original team/camera/model geometry, random room texture phase, full projected health/morale/shield/elite/buff UI, warning's manual .25 seek/2500 fit, complete attacks/skills/VFX and original missing shaders/resources remain open. Boss small bars remain absent. Final full-Editor-exit save protection is still deferred; Unity must remain visible during development and acceptance. Independent frozen runtime acceptance is required next and cannot be replaced by this development report.

## Final development verification and frozen handoff

Final ui-events1x/local2both pass strong3wins, format3/rule2/final65/58/44,19000unclaimed→manual19400→repeat19400, return baseline/cameras and Console0. Source-flow ComparisonVersion2 checks final actual same-frame notification startup, not just self-reported UI age. Runtime maximum movement residual2e-6world units is native float comparison against specified local standing-position adapter, not a video-pixel identity claim. Native source curve export/fresh code/architecture/compile/Console/Play=false and protected currentd4b checks are retained. A comparison-tool failure that tried to read a deleted Widget during the normal closed-room teardown was corrected by explicitly recording closed samples and asserting their native sequences are already null; no live owner missing its UI is exempted.

Current5phase development boundary recording predates the last synchronous UI callbacks, so it is retained as that scope. Current weak/reentry reruns the final callbacks; the independent frozen reviewer must rerun clear/jump/exit/hidden/birth ownership on the exact final candidate. Earlier independent15/16and unchanged business/legacy dependencies are carryover only within their actual scopes. Fresh independent runtime review has not yet completed at this handoff.
