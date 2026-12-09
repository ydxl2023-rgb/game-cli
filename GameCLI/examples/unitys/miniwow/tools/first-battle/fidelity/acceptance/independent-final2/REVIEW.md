# MW-024 independent final2 acceptance — failed / returned

2026-12-01. Independent reviewer `acceptance_source`, distinct from implementation. Followed battle acceptance skill. No delivery code/assets were edited. Unity was exclusively held during tests, then safely returned to development after full-editor-exit save verification and visible restart.

Frozen target: miniwow/client, stage 101001, CANDIDATE-native-final2.json, 902 files. Independent initial SHA-256 recomputation found zero differences (`candidate-check.json`). Configured rule version2. The candidate explicitly declares missing world exploration/stamina projection and absent local star data. They are not passed by this report. Compilation/code/architecture passes were supplied by development for this frozen candidate; this reviewer did not rerun those static checks. Actual runtime checks below are independent.

## Failed defects requiring development

1. **Synchronous map screenshot can fail during real opening/reopening.** Boundary run produced two actual errors from `UIBattleEntry.Active:60`: requested 720×1600 capture exceeds current RT1036×743, and CaptureScreenshotAsTexture called before end-of-frame. Both raw messages and stacks are in `boundary-console.json` and `boundary.jsonl`. Fault-retry run reproduced both errors in addition to its intentional invalid-model exception. The original ShotBg alpha remains0, so these errors are not justified by a required visible screenshot transition.
2. **Map fixed boss cell misses the “1.山脚” sub-name and its black backing.** Exact original244.000s frame shows the label at the boss icon; final2 `strong-map-bottom.png` lacks it. Local source config already contains the name; this is not an account-state difference. Reference source244 frame retained as `reference-244000ms.png`.
3. **Boss has both top large HP bar and small actor bar.** Actual healthy-run frame49.99913s / raw00983.jpg retained upright as `boss-dual-bars.png`. Lanes2/3 visibly have both bars simultaneously. Requirement is large boss bar only; normal enemies/heroes retain their small bars. Later health refresh must not reactivate the boss small bar. No injected battle data was used to obtain this evidence.

## Independent business/runtime matrix

| Check | Result and actual evidence |
| --- | --- |
| Natural first-stage UI route | **passed**: real task→ExploreBtn→map→stage→detail close/reopen→locked-reward tooltip→gather→depart, raycast-validated clicks. |
| Three lanes and healthy result | **passed**: three actual room objects, distinct source model skeletons, 3/3 wins; final HP65/58/44. Before final playback completion there was no pass/receipt. |
| Manual first-clear400 | **passed**: 19000 before finish and after return; real TaskClick changes to19400; duplicate claim and duplicate after reload remain19400. |
| Defeat/retry | **passed**: weak input yields1/3 wins, HP0/0/44, no pass or claim; retry completes a new attempt; gold19000. |
| Late A after B / reload | **passed** for both healthy and weak routes: late A not accepted, report staysB, two completion receipts; reload retains last attempt and correct balance. |
| Unequal-health real three-edit route | **passed**: pre-login isolated party71/89/100; three real Member0→HeroSwap operations, fourth control disabled; same attempt throughout. Live display order models133/129/125, HP100/89/71, correct actual skeletons; saved report retains corresponding instance/model/health with explicit displayOrder. Final HP by model125/133/129 is36/58/33. Stats popup and town return exercised. |
| Rule snapshot freeze / current config changes | **passed**: two independent DeploymentFreeze calls preserve original report, attempt and rule version, compare complete expected/actual reports after live wave health/power/version mutation; repeated call remains version2 and same formation, supporting finally restoration. |
| Eligibility | **passed**: missing, unowned, duplicate, healing party rejected via actual entity method; detached identical inputs produce identical ordered formations, without progress/receipt/gold increments. |
| True loading exit → immediate new entrance | **passed behavior; failed Console**: real GatherBack/new Gather route, wasLoading=true, new attempt differs; old OnOpened/FightFinished/FightClosed deliveries do not replace the current runtime/context or write progress. New attempt reaches three rooms and returns cameras/rooms/town to baseline. Screenshot errors above prevent a clean overall pass. |
| Long skill 1×/2× and frozen replay | **passed**: actual Spine clip skill paused while view advances10s; cursor/effects held. Same two-target damage then single-target heal trace, same maxima despite changed live wave health; normal2136 vs fast1088 simulated frames, both finished. `boundary-track.json` retains full traces. |
| Actual invalid-model cleanup and retry | **passed cleanup/retry; failed unexpected Console**: real gather then invalid pending model triggers expected IndexOutOfRangeException in Assemble; retired runtime destroyed/stopped, rooms0, no attempt/receipt/gold, cameras baseline. New actual gather reaches three rooms and closes cleanly. Separate two screenshot errors remain actual defects. |
| Pre-change claimed report | **passed**: legacy fixture loads with nonempty old actions, stage passed, claimed=true, gold19400; repeated claim does not add currency. |
| Console | Strong, weak, party retry, legacy each recorded0. Boundary has2 real screenshot errors. Fault has1 intentional invalid-model exception plus2 real screenshot errors. No blanket Console-zero claim. |

First party attempt stopped at an incorrect acceptance assertion that compared stable serialized lane-array order to visual order. Actual report retained correct displayOrder and identity. Attempt1 raw files are retained in `party-attempt1`; corrected check sorts by displayOrder and full party test passed. The first fault assertion expected the invalid ID literal in its exception text; actual exception is an invalid sprite-array index. All cleanup/retry assertions had passed before that diagnostic assertion. `fault-result-status.json` explicitly separates this script expectation from the expected fault and actual screenshot defects; no evidence was rewritten to conceal either.

## Visual findings and remaining scope

Independent full flow uses actual 720×1600 Game View backbuffer. PNG dimensions were checked, not inferred from an Editor window thumbnail. Strong recording has1266 original frames spanning0.009–64.276s; party retry has865 original frames. Native capture timestamps and files are retained without recompression in stage raw archives. MP4 copies are for viewing; original JPEG97 samples remain authoritative for event timing, with their compression limits.

- **passed targeted regression**: map now visibly starts zoomed/dark and shrinks to final scale; footer, roster, close/title enter in stages. `map-onset.jpg` retains source event progression. This fixes final1's immediate-complete map appearance.
- **passed targeted resting landscape regression**: original forest, trees, torch, rock, cloud layers and dark ground are present in current real render; native texture ST defect no longer produces the flat stretched strip. Exact original244 reference and native are paired in `ui-paired-contact.jpg`. This is a resting visual comparison, not a claim that live exploration/parallax states are implemented.
- **passed targeted result fade regression**: actual top-left RGB47/38/31 changes through29/24/20,16/12/9,7/6/4 to5/4/2 at times59.995→60.145s, then holds; consistent with the source roughly0.208s QuadOut fade at the captured sampling rate. `outcome-fade-contact.jpg` / `outcome-fade-pixels.json` retain evidence.
- Actual owned three-hero footer now includes occupation badges, real configured level, selection and selected name. It is no longer the two fixed faces of final1. Source/current account ordering is not forced equal. No star count was invented.
- Three world party actors were independently counted and source skeleton ownership checked; no extra matching UGUI party actor rendered. Party movement recording shows swapped two actors move while the third remains in its idle position/pose. No runtime animation-name telemetry for that unchanged third actor exists in this frozen diagnostic, so no claim of a separately instrumented idle clip-name check is made.
- World gathering/camera/circles, portal/march, iris closure, three lanes, total result and return are retained continuously. Current montage confirms their progression; pixel-exact equivalence of every attack/hit VFX and every animation frame is **incomplete**, not inferred from matching source mechanisms. Source/current frame pairs with different header-ribbon phases are labeled and not treated as defects.
- Full source map multi-hero world exploration/stamina/status-head projection and local stars remain **incomplete**, as declared by candidate. Actual reference244 shows those extra statuses/heads; current single selected head is not equivalent. Different player/NPC town state is kept real and not moved/hidden to imitate another account.
- A possible empty-title discrepancy from an old243 aggregate was investigated and **withdrawn** after reading exact source244: both show 新生平原. It is not a delivery defect.

Reference analysis helper whole-video deep scan failed at tile23 around542.934s; raw failure is recorded. A local FFmpeg aggregate limited to the authorized240–310s interval succeeded; command/stdout/stderr are preserved. Exact source244 frame was reused from the same-session analyze-video evidence. The failed helper does not affect actual Unity flow evidence.

## Save protection and handback

Every stage used hardened immutable Backup/Restore, paused before restoration, reread matching fingerprints, and stopped Play. `fixture-restoration-summary.json` independently cross-checks six stage logs, all true/isPlaying=false. Failed scripts also reached finally restoration. Per-test archives were retained.

Reviewer then atomically requested Editor exit, verified native Unity process list empty, and ran external native guard against both immutable archives with SHA256 `5d700305bd13e3997ed89dc9b6c630613267e325d0ac7412b2e908b841580e05`: **verified=true** (`final-external-guard.json`). Unity was reopened with WindowStyle Normal; native ShowWindow/foreground evidence records PID2244, HWND2363210, visible=true and foreground=true. Final queried Play state false. These window identities are historical evidence, not a promise they never change.

Original village hash49841f5a727cf0ffe56ae3693dec06ed has **not been recovered**. This protection verifies the known current fixture e7112d3b7eff94e9d9a95e68cc476108 only. Original-account recovery is not claimed.

Overall **failed / returned to development**, due to three current defects above plus disclosed incomplete fidelity items. Business protections are independently verified on final2. Do not mark the overall goal complete; fixes require current-version targeted independent retest, with raw evidence retained.
