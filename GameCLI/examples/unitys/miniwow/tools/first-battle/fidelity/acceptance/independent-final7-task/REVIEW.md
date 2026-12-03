# Independent final7 TaskCom acceptance

2026-12-01, acceptance_final4, independent from delivery implementation. Battle acceptance skill and shared rules applied. Target: `examples/unitys/miniwow/client`. This targeted acceptance changes only tools-side diagnostic files; no delivery Assets/config/code changes.

Frozen candidate: `exact/CANDIDATE-native-final7.json`, 1168 files, SHA256 `5b20dd91797b9777d5d5d7e498f925a72aa68c111c78640c3e62b09e4d84d4c6`. Independent before/after checks both have zero changed files. Later root changes are outside this frozen review.

| Gate | Result | Evidence / boundary |
|---|---|---|
| Real Active task projection | passed | Actual task 60111 remains Active, progress 0; displayed description and source spacing match. Full durable village JSON hash and gold unchanged throughout targeted samples. |
| Original font, icon, skin, sizing | passed | FangZhengLanTing, 30 canvas units = 20 source pixels, color (39,19,12), no Outline/Shadow/best-fit. Shared monochrome hub_button_14_0, original controller tints and sliced paper backings. Root width equals preferred text width +130.5 canvas units, height105. Original title gutters/relations and 1.5 conversion checked against `exact/MAP-TASK-SOURCE.md` and `map-task-source-full.json`. |
| Status transitions | passed | Detached TaskEntity UI-only samples: Active -> Completed -> Claiming -> Claimed -> null -> Active. Completed/Claiming show completion skin/check, Claimed/null hide whole component and clear text, next Active reactivates. Actual live task never changed from Active. Claiming is explicitly injected presentation data, not a claim transaction. |
| Short/long localized task descriptions | passed | Actual exported definitions used on detached tasks, width tracks preferredWidth. These samples are synthetic and do not pretend to be current account progress. |
| Save / cleanup | passed | Backup Restore fingerprint matches pretest d4b values; stop followed by explicit status reports Play=false; Console errors0. |
| Whole map exploration avatars/action power | failed, separate defect | Not covered or repaired by TaskCom. Current final7 uses owned heroes instead of actual dispatched exploration collection; see sibling route report and `exact/MAP-EXPLORATION-GAP.md`. |

Raw evidence: `task.jsonl`, all `task-*.json/png`, `raw-frames.zip` (140 original frames), `frames.tsv`, `unity-playthrough.mp4` (7.32662249 seconds), `source.txt`, candidate before/after checks, and SHA256 index. No reward transaction was performed in this targeted test. The separate real route tests manual claim.

The initial external diagnostic DLL compilation omitted TextRenderingModule and stdout decoding initially assumed GBK; the second tools-only build added that module and UTF-8 capture and succeeded. Both attempts are retained. These were harness corrections, not delivery compile defects.

Save limitation: original village fingerprint `49841f5a727cf0ffe56ae3693dec06ed` remains unrecovered. This round preserves current committed d4b, not the unavailable original. No full Editor-exit guard was repeated; the earlier final4 full-exit guard is separately versioned evidence.
