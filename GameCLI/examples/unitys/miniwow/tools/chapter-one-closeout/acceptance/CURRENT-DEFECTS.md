# Frozen candidate independent rejection

Candidate `candidate-current.json`, SHA256 `5afb1d091599d53199d2a34d163647d3efcc0c0eb0a5fef0defe80a12675bc91`, 5288 files. Independent execution on 2026-12-03. This candidate is not accepted; no delivery Assets/config changes were made by this reviewer.

## A01 — missing horn resident binding blocks the natural task route

**failed, P1.** A real Home `TaskClick` at active task60112 follows configured `Navigate(60004)` and throws `InvalidOperationException: Missing resident binding: 60004`. The actual stack is `HomeScene.GetResident` → `CalculateResidentRoute` → `HomeVillageRuntime.NavigateResident` → `HomeRuntime.NavigateResident` → `HomeSystem.OnResidentNavigationRequested` → `RecruitSystem.OnPresentation` → task guide. The guide ends at node0 without completing the task. The actual `HornClick` rectangle is x1738–1855 while the screen width is1080; hit testing returns no target. The player remains at the restored spawn position. `pendingHorn` is0, so this observation is not a video-startup failure.

Raw evidence:

- `current-tail-validation-02/readonly-console/console.json` and `unity.jsonl`: original unfiltered error entries and full stack; Console was not cleared.
- `current-tail-validation-02/normal-route-readonly/viewport.json`, `guide.json`, `home.json` and its raw CLI: actual offscreen horn, terminated guide and Home state.
- `current-tail-validation-02/guide-60112-*.json`: repeated real guide observations; only a finished guide was retried through actual Home task pointers.
- `current-tail-validation-02/checkpoint-provenance.json`, `exact-isolated-checkpoint.json`: exact isolated preferences carried from the prior independent tail. This is a supplementary reproduction, not a complete fresh-player run.
- `current-tail-validation-02/defect-abort/`: normal production Return used to retire this known failing case; the final runner timeout after that explicit return is secondary, not the root defect.
- `current-tail-validation-02/isolated-tail-validation-restored-logical.json`, `-stopped.json`, `-native-after.json`, `-frozen-after.json`: original user restored, both Play flags false, current native archive equality and all5288 candidate files unchanged.

The earlier fresh04 task60106 failure was initially attributed to an omitted Brother bubble in the acceptance loop. That explanation was incomplete. Development subsequently compared the actual scene diff and confirmed that both60021 and60004 rows were removed by full hospital reconstruction. This is source/diff confirmation supplied by development; no claim is made that60021 has independently preserved a runtime Console stack yet. Do not work around missing navigation by direct callbacks, teleportation, or offscreen `Button.onClick` invocation.

## Execution classification

`current-fresh-01` failed before Play on the official screenshot path restriction; no fixture was installed. `current-fresh-02` reached natural movie completion and first-water recovery, then the runner omitted the real Claim phase after the configured dialogue input delay. `current-fresh-03` reached actual initial recruitment, then omitted normal task navigation after a full Play restart before repair. Those raw failures remain.

`current-fresh-04` naturally reached the tenth first-chapter task60106, with real full Play restarts, clinic construction/purchase/craft/treatment/exploration and logical/native restoration. It is incomplete. Its reused fixed-name PNGs cannot establish current-frame provenance; only its unique raw recording segments and manifests can be used as visual evidence. `current-tail-validation-01` advanced through actual Brother dialogue, manual60106 claim and full restart, then failed on a readonly IPC cancellation while at60112. It is supplementary only.

Independent full-project code and architecture checks passed on this candidate (`current-code-report.json`, `current-architecture-report.json`). Static passing does not resolve A01. Opening skip/boundary, old completed-chapter migration, feature direct-intent, full battle, viewport and supplementary paid-horn acceptance remain unexecuted against this candidate. The prepared runners and external observer compilations are tools, not passing gameplay evidence.

The reviewer returns Unity to development after confirming restoration. The next candidate needs a new immutable manifest, unchanged current-user native protection, and a fresh complete natural18 run on the repaired version before sign-off.

## A01 recheck on navigation repair

Candidate `candidate-navigation-repaired.json`, SHA256 `7b6aad8d29247d92759090fbeb0885919734c65cb721f19379cb0a9aa4b8b9ca`, retains5288 files. Its `repaired-tail-02` independently passed the real60112 guide, actual movie, two free heroes, inn route/economy, first battle, manual400, chapter2 boundary and full Play restart. Its starting checkpoint was active60112, with60106 already claimed; `qualification.json` corrects an inherited static scope label. It is not full-fresh acceptance. `repaired-fresh-01` independently reached and completed the actual60106 conversation through normal navigation. A01 is therefore repaired in the navigation candidate; the new candidate is still rejected for A02 below.

`repaired-tail-01` stopped before any fixture because Login did not become ready while Launch remained at gameTime0.04. Console was0. The harness had deferred the existing SetResolution/GameView activation until after Login. This was corrected in all Play/restart entries by waiting for the read-only Play bridge, then activating the existing GameView before LoginReady. Original typed/native values were independently compared, restored and stopped in `repaired-startup-recovery-01`; no business fixture was installed in that failed attempt.

## A02 — ordinary60106 reward display indexes a missing item slot

**failed, P1.** In the complete new-player `repaired-fresh-01` run, task60106 naturally completes. After an actual full Stop→Play reload, its real Home TaskClick claims the configured one83010 reward. The business transaction commits60106 Claimed and83010 inventory1. The subsequent normal TaskClaimed display throws `IndexOutOfRangeException` in `UIHomeOpening.PlayRewardQueue`, `UIHomeOpening.Rewards.cs:79`, at `icon.sprite = rewardSprites[slot]`. The actual stack continues through `PlayTaskRewards:47`, `HomeSystem.OnTaskClaimed:508` and the product event dispatcher. The acceptance control catches the new real Console error and stops; this is not a harness timing failure.

Readonly source/prefab confirmation: `UIHomeOpening.prefab` serializes rewardItemIds for70001,77001–77006,77101–77106,77011–77016 and77111–77116.83010 is absent, so Array.IndexOf returns-1. `MiniwowStoryDetailsSetup.InstallOpening` builds both arrays solely from HomeBuildingItemConfig. That table also lacks83010. The caption path immediately below the failing icon access also looks up HomeBuildingItemConfig[reward.Id]; merely suppressing the sprite exception leaves the data contract unresolved. Development must use the actual product item/reward presentation mechanism and cover configured first-chapter rewards, preserving their original resources and localized names.

Raw evidence:

- `repaired-fresh-01/failure-console.json`, `unexpected-error-after-TaskClick-2892818083696400.json`, `unity.jsonl` and `FAILURE.txt` preserve the normal claim and exact production stack.
- `repaired-fresh-01/fixture-preferences-before-restore.json` proves60106 status2/progress1,83010 inventory1 and recruitment receipt60106. The failure is in presentation after the accepted economy transaction.
- `repaired-fresh-01/runner-source-at-start/` preserves the exact scripts actually loaded for this run.
- `repaired-fresh-01/actual-treatment-before-interruption.json` has real Healing2; `actual-exploration-before-interruption.json` has real Leaving1. Opening passive native logs record prepared/started/finished with max video frame715. These are partial natural-run observations, not a complete18 pass.
- `repaired-fresh-01/restored-logical.json`, `native-after.json`, `frozen-after.json` and the final run/status response in `unity.jsonl` prove exact original typed/native restoration, no5288-file candidate drift, and both Play flags false. The fixed backup file is absent. Console is retained without clearing.

Remaining independent matrices are still pending. A02 returns to development; no delivery edits are made by the reviewer.

## Current reward-repaired candidate final recheck

Candidate `6e26125ab9d715c23b837dd32166f778008f05ea65cd7459ee5e01e7fa27d829`,5290files, independently passes this session's authorized first-chapter local delivery requirements. `reward-claim-independent-01` proves the actual83010 sprite/caption and once-only inventory change; `final-fresh-01` proves all18natural tasks, both repaired navigation paths, actual first battle, manual400, fullPlay interruptions, economy and chapter2boundary. The completed current matrices, limitations and exact restoration evidence are in `REPORT.md` and `SUMMARY.json`.

This closes A01/A02 for the current candidate without relabeling the original rejected candidates or raw failures. No additional product defect was established by the preserved comparator/sampling failures. The final current-user integrity audit covers48completed protected cases, all5290frozen files unchanged, and finalPlayflags false. Unity ownership is returned to root.
