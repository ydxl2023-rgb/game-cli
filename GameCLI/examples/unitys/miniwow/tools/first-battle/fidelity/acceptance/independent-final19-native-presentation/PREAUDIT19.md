# Independent final19 preparation — not acceptance

Status: source and raw-resource investigation only. Root owns Unity, Assets and configuration. No final19 candidate has been frozen or handed over; none of the checks below represents a final19 runtime pass.

## Health contract traced from original inputs

- The original `BattleCharacterAttr` component is 100×50 and explicitly serializes pivot (.5, 1), pivot-as-anchor true. The equivalent UGUI bottom-center pivot is (.5, 0). This follows block0 bytes, not the default GObject pivot. See `native-root-pivots.json` and reproducible `read_root_pivots.py`.
- HP and shield top-left (20,28), 59×13; morale (20,39), 59×8. Relative to the component anchor, HP top-left is (-30,-22), center (-.5,-15.5) in original UI coordinates. At 1.5× and Y-up these become (-45,+33) and (-.75,+23.25).
- The original `LoadAttrBar` uses the model Text mount with the source -.2 world-Y adjustment. `UIManager.ShowComponent` does not override the component pivot.
- HP/shield/morale and Boss bar/red all serialize horizontal, left-origin, clockwise fills. These use continuous image fill, not integer-width resizing. The shield template's .58 is authored template data, not live battle shield. See `native-progress-fill-flags.json` and `read_native_progress.py`.
- Original local health transition invokes `.TweenValue(current, .1f)`; Boss invokes `.TweenValue(current, .5f)` on the bar and immediately assigns the red image fill. The public pinned GProgressBar reader uses linear easing and starts an interrupted tween from its displayed value.
- Pinned public reader commit: `798fc47e4349be37cd16763ee9c356e61212f0dc`. Public reader is supporting reference, not recovered original native method bodies. The original build includes custom pooling members absent in the public reader.

## Original projection and warning mechanism

- Original Stage Camera is resolved from `extracted-resources/webdata/data.unity3d`: `level0` GameObject 4, Camera 13 (orthographic size 5), MonoBehaviour 20. Script resolves to FairyGUI.StageCamera at globalgamemanagers.assets 1029. Serialized tail `01000000` is consistent with `constantSize=true` under the inspected public schema. See `original-stage-camera-objects.json` and `original-fairygui-type-contracts.json`. The tail and metadata do not recover method bodies.
- Reproducible readers are now saved as `read_original_stage_camera.py` and `read_original_fairygui_metadata.py`; their `*-reproduced.json` outputs preserve the original camera tree and resolved type metadata. The five metadata type outputs compare exactly with the earlier extraction. Camera tree explicitly confirms `orthographic=true`, `orthographic size=5`.
- Original `UIUtils.unitsPerPixel` explicitly uses `StageCamera.main.orthographicSize * 2 / 1560`; `ShowSpine` sets root scale to requested scale divided by that value. GoWrapper/GGraph readers do not introduce width fitting. Empty animation name does not restart or seek the animation.
- Original `bossComing` graph is 0×0 at (360,182), centered by parent relations; original native warning clip is one second. Source prefab scale .65 is overwritten by ShowSpine.
- With source StageCamera ortho 5 and native content factor 1.5, the traced skeleton-to-canvas coefficient is 234. Target SkeletonGraphic additionally multiplies vertices by its MeshScale (`canvas.referencePixelsPerUnit`, normally 100), so transform scale must be `234 / referencePixelsPerUnit` (normally 2.34). Acceptance must record actual SkeletonDataAsset scale, SG MeshScale, transform scale, canvas scale and final composition. Direct scale 234 on SG would apply the factor twice.
- Original battle camera is (-4.5,0,-15), ortho 10.5 before narrow-aspect correction. At reference 720×1600, corrected ortho is 10.769230769, room world width 9.692307692 and row height 5.1. At target 1080×2400, row centers are approximately 602.742857/1200/1797.257143 and native row height 568.285714. Integer 1080×570 RT dimensions must not silently change the source camera aspect.
- Original character column inputs: heroes 125/129/133 = 0/1/1; monsters 30001/30005 = 0, 30003 = 1, elite 30006 = 2, Boss 50001 = 1. Original row random sequence/arrival order is unavailable; compare permitted source ranges and native columns, without claiming recovered original random state.

## Prepared historical inputs and required fresh gates

`fixtures/provenance.json` lists byte-preserved historical generated reports and explicitly labelled optional-field-absence derivatives. Run `prepare_fixtures.py` to reproduce them. None is the user's original account archive.

1. The historical flat-actions fixture must reload twice through the actual login path, preserving stage 101001, claim receipt, task claim state and 19400 gold. Duplicate claim must keep 19400. Missing optional dispatch and receipt fields must not cause load-time save rewriting.
2. Pre19 strong and weak format3/rule2 reports must deserialize and actually replay as `FightLane`, both at 1× and local 2×. In weak reports heroes begin with HP 15/40/100 and must show .15/.40/1 against legacy hero maximum 100, rather than all full bars.
3. Frozen maximum fallback for historical enemies is opening report HP. Column/Boss/Elite fallback comes from immutable original arrays, not current mutable runtime tables. Mutate current config only in isolated RAM and restore in `finally`; compare replay identities, maxima, source columns, HP traces and outcomes.
4. New reports must freeze maximum/column/quality fields explicitly. Use a report with distinct current/max health and contradictory current table metadata to demonstrate the report takes precedence.
5. Capture actual Boss spawn and damage: exactly one large bar per active Boss row; no Boss small component even if hidden. Verify ordinary/elite small components, native root pivot/fill geometry, source mount projection and UI transition timing in raw rendered frames.
6. Re-run official authoring idempotence against the new frozen manifest, live speed and clock observations, all five real close/reentry phases, strong manual400/duplicate claim, weak/retry and direct legacy cases. Carry-forward final18 hashes alone no longer prove legacy compatibility after report/hierarchy/health changes.

## Known observer adaptation

Final17 external room observer assumes Transform health bars, a SpriteRenderer alpha and a room-owned heroHealthFade. Final19 uses BattleHealthIndicator with CanvasGroup and indicator-owned fade/health tweens; external observers must be adapted before use. `MW024IndependentProbe.Playback` was also identified to root as retaining the old `Dictionary<int, Transform>` and `.94` width conversion. Do not invoke that old replay entry as final19 evidence.

Distinct final19 external room/hit/entrance/speed/loading/effect observer source has been prepared, but not compiled or loaded. `IndependentLegacy19.cs` replaces the fresh pending report within the same real GatherClick call stack, preserving the Home context and using historical input for actual room playback. Its optional config changes are RAM-only and must be restored in runner `finally`. `run_legacy_replay.py` requires the authorized frozen19 manifest SHA, preserves raw GPU frames and CLI logs, and checks the entire frozen candidate before and after. Python syntax checks passed; these preparation checks are not runtime acceptance.

## Operational safety

Only operate Unity following explicit root freeze/handover. Keep Unity visible. Backup native d4b before Play, restore before Stop, then run external guard with Play=false; expected immutable SHA `53322bb25d81684f2500ad55692834724f3941ca84f58793d1dc601923cc0635`. Never substitute obsolete e711 or claim recovery of original account 49841. Preserve raw failing attempts; independent acceptance reports defects to root without editing delivery.
