# MW-024 independent final candidate 1 — returned to development

Date: 2026-12-01. Reviewer: independent `acceptance_source` agent; no delivery code or asset edits. Applied `skills/oathx/system/battle/acceptance/SKILL.md`.

Target: `examples/unitys/miniwow/client`, stage 101001, candidate `exact/CANDIDATE-native-final1.json`. Independently recomputed all 861 listed SHA-256 values before Play: zero differences (`candidate-check.json`). Resolution was set in Unity to 720 × 1600; actual rendered PNG dimensions and probe backbuffer dimensions were both checked. Reference remains `D:/sv_client/参考视频.mp4` 240–310 seconds, 720 × 1600.

## Failed — visual transition omissions

1. **Map entrance animation absent.** `map-onset.jpg` shows the last town frame at capture 0.671 s (`00013.jpg`), followed by the complete map at 0.713 s (`00014.jpg`). The map is already at its final scale and bottom controls/title are already visible. Subsequent samples through 1.464 s do not show the source BG/BossLayer 2→1 scale or staggered controls. The source `ExploreMapPage.anim` has explicit scale, color, alpha, and staged position tracks; its transition data is retained in `source-transitions.json`. This is not explained by insufficient delay before the first screenshot: recording began before the actual ExploreBtn click, and the immediately adjacent raw frames are retained.
2. **Total-result backdrop fade absent.** Last three-lane frame is 57.742 s (`01143.jpg`); first total-result frame is 57.786 s (`01144.jpg`). Background is immediately fully dark and remains unchanged at 57.835, 57.886, 57.935, 57.986, and 58.035 s. Source `GroupBattleOverviewPage.in` animates bg alpha 0→0.9 over 0.20833334 s with ease 5. `result-onset.jpg` and `outcome-backdrop-observations.json` retain the temporal and pixel evidence. Top-left 100 × 100 mean RGB changes directly from (47,38,31) to approximately (.099,.108,.130), which is already unchanged throughout the expected fade interval. Header task strip does animate; that does not satisfy the missing backdrop transition.

Both defects returned to the implementing agent. Unity was handed back only after the fixture had been restored and Play stopped. Reviewer will not alter delivery during acceptance.

Additional map visual omissions confirmed from `strong-map-bottom.png`, against the retained source map frame `acceptance/strict-round4/refmap.jpg` and the three owned identities retained in `strong-report.json`:

- **Owned roster projection missing in final1:** current account has three owned combat heroes, but the map footer shows only two fixed portraits plus four empty slots. It also lacks the reference portrait profession/star markings, level badges, selected outline and selected-name presentation. Source account portrait identities/counts themselves depend on ownership; the failure is the current account's third owned hero being omitted and the missing component decoration, not choosing a specific reference account's hero IDs.
- **Lower landscape composition differs:** reference frame has foreground trees/clouds and a dark gradient into the footer; current final1 has a low, horizontally stretched plain landscape strip. Source rest-board and scene layering must be checked together; restoring only the map entrance timing does not resolve this visible static mismatch.
- **World hero status projection incomplete:** final1 displays one fixed player-marker portrait without the source state/profession/head decoration. The exact number of world markers is state-dependent and is not asserted to equal a different account screenshot. The absence of a real per-hero world-state projection remains incomplete and must be audited against actual target state before final acceptance.

Development has started a separate candidate addressing map motion, result fade, and roster projection. That does not retroactively change this frozen-candidate finding.

## Passed — current candidate strong functional route

One real UI route was run via raycast-validated controls: town task → original ExploreBtn → map → stage → detail close/reopen → locked fourth-stage reward tooltip → gather → depart → three actual battle rooms → result → return → manual task claim. `strong.jsonl` retains every Unity CLI argument, raw stdout/stderr, and timestamp. No fixture action was used to force the battle result.

- Before completion: no passed stage, no receipt, gold 19000. Three world actors with distinct source skeletons owned by NativeGathering; no matching hero portraits rendered as duplicate UI actors.
- Actual strong result: 3/3 wins, final hero health 65/58/44; persisted report retained in `strong-report.json`.
- Before manual claim and after return: gold 19000. Task click: gold 19400. Duplicate claim: remains 19400.
- Second run B finished. Replayed late notification A was rejected; latest report stayed B. There were exactly two completion receipts.
- Stop/start Play and real EnterGame retained B, stage 101001 passed, claimed=true, gold 19400. Duplicate claim after reload still did not increase gold.
- Return released rooms to zero, restored baseline cameras, and town `homeReady=true`.
- Console errors: zero (`strong-console.json`). `strong-result-status.json` reports only this strong script passed, not overall acceptance.
- Hardened Backup/Restore retained the immutable per-test archive, paused before restoring, reread the fingerprint, then stopped Play. Restored fingerprint matched its pre-test value. It matches the known current fixture, **not the lost original village**.

## Incomplete on this frozen candidate

Weak-party defeat/retry, three real formation edits plus exhausted edit limit, unequal-HP identity through edited settlement, unchanged third hero idle behavior, legacy-save route, true loading-exit/immediate-new-entry callback isolation, injected invalid-model cleanup, and normal/fast long skill hold are not final-candidate passes. These had historical tests/source review, which are not substituted for new delivery evidence. The planned weak/party/legacy/boundary scripts were deliberately not run after the two visual defects were confirmed. Detailed aggregate/full-size comparison of all combat/attack/hit effects is also incomplete for this candidate.

Full-editor-exit native registry guard verification remains pending after development resumes. No external restoration was attempted while Unity was alive. The original village hash `49841f5a727cf0ffe56ae3693dec06ed` has **not been recovered**; current fixture village hash is `e7112d3b7eff94e9d9a95e68cc476108`. Passing test restoration is not original-account recovery.

## Raw evidence

`raw-gameview-frames.zip` stores all 1230 original JPG samples, `frames.tsv`, done marker, and encode manifest without recompression. Original capture directory is also retained at `client/Library/MW024Visual/5f3b3c5f25a84bb989eb769e67f659cb`. Capture spans 0.018–62.155 s; `unity-playthrough.mp4` is the derived 24 fps viewing copy. Full-size render screenshots include gather, battle, result, return, map bottom, and locked reward tooltip. `sha256.json` hashes evidence files; the evidence hash does not imply overall acceptance.

Overall: **failed / returned to development**, with strong business route passed and the remaining final-version matrix incomplete. Do not mark goal complete.
