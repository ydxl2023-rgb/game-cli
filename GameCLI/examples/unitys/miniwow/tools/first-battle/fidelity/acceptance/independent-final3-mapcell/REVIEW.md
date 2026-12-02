# Independent final3 MapCell review record

2026-12-01. The actual tests in this directory were executed by the prior independent reviewer `acceptance_source`, distinct from root implementation. After the intentional task interruption, `acceptance_final4` audited these preserved raw outputs and completed this written record; it did not rerun or claim personal execution of this full route. No delivery code/Assets were changed during the review.

Input: `CANDIDATE-native-final3.json`,1112files, manifestSHA256 `4a3ece3d55cf50c2035331bf282e7f1c723854190e74b365faebdffdc1e0dce4`. Both original before/after hash checks report0mismatches. Overall result is returned for footer corrections, with the MapCell and gameplay scope passed as below. The later final4 footer pass is separate.

## Passed from preserved independent runtime evidence

- Actual fixed MapCell uses configured scene and stage labels, original backing, and source9slice geometry. `strong-map-in-handoff.json` records captions at alpha0through entrance times0.072/0.189/0.305/0.426, then overlapping native entrance layer0 and idle layer1 after elapsed0.509. The remaining caption fade continues; both captions finish at alpha1. `mapcell-in-idle-contact.jpg` preserves visible progression.
- StageClick is active, interactable and receives the first raycast after the half-second handoff. The real route used it. Source caption value equality and backing width91.5versus stage width82.5(native units) preserve the6source-pixel width relation.
- Four actual Invalidate calls keep the same page/cell instance and advance, rather than restart, animation time. Closing and reopening produces a new instance whose entrance starts independently, then reaches idle. See repeated-invalidate/reopened JSON files.
- The real route includes original explore entry, stage details/back/reopen, locked-drop preview, three native gathering actors, departure, three rooms, settlement and return. The resulting report has3wins and final route health65/58/44. At settlement, gold19000 and unclaimed; after real manual claim, duplicate claim, relogin and another completed match it stays19400. A late first attempt is rejected and the second attempt remains current, with two receipts. `strong.jsonl`, result/report/reloaded JSON and screenshots retain the authority, not just result-status=true.
- Console errors0. Finally restored the test's captured fingerprint and polled Play=false at10:46:33UTC. Raw1299frames spanning0.0134→66.6315seconds are retained unmodified in `raw-frames.zip`, with original timestamps and a viewing capture.

## Failed footer visual scope

The original map-specific0.7return-arrow scale was erased by scale normalization. The frozen arrow measured116×96source pixels at center(60,1554.67), versus required81.2×67.2 at(60,1529). The region button used an approximate233.33×86.67rectangle instead of238×94.35, and its native text size/style differed from the actual single-line font/color gears. Original assets were present. `controls-source-vs-frozen.json` and copied source records preserve the evidence. Root subsequently fixed these in final4; this report does not retroactively mark final3 passed.

## Limits and later safeguard

The earlier handoff unexpectedly found a running Home/NativeGathering scene; raw `handoff-stop.jsonl` preserves the observed state and safe stop. Its cause was not established. It is not proof of a stale callback defect.

No full map world multi-hero exploration/stamina projection, local star state or frame-exact combat-VFX acceptance is inferred. Original village recovery remains unresolved. Final3 intentionally deferred the complete Editor exit/native-byte guard to the next targeted footer review. That final4 successor preserved the then-existing d4b pre-test state, whose extra committed receipt was already present before that test, and verified it after full Editor exit; see `../independent-final4-controls-retry1/REVIEW.md` for the exact bytes/baseline change and visible reopen evidence.
