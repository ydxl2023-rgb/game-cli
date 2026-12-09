# Obtained-hero cloned skill icon anchor repair

The R screenshot `activation138-actual-model-and-initial-star-skills.png` has SHA256 `4a86c3a73837c082fef04d3ffd2a67446a64cbb6a80a99da9bb7ac8fc2a27a6c`. B inspected it directly. The visible purple sliver at the left edge is SkillIcon1; SkillIcon2 is completely outside the left edge. There are exactly three skill icon nodes, not a leftover fourth icon. This is an authoring defect introduced by B's cloning loop.

The original source-derived UIHomeOpening/RecruitPresentation is flat: SkillIcon0 and all three frames/shades are siblings. The retained original NewHero page has only the first unlocked icon, with the other two original frames covered by shades/locks. The source adaptation in `tools/prebattle-fidelity/build-details.py` creates only SkillIcon0; native source has frame anchors left(0), center(.5), right(1). B's new clone loop instantiated icons1/2 under the same parent and positioned them with the frame anchored-position delta, but failed to copy the corresponding anchor. Both clones retained icon0's anchor(0,0). The NewHeroVisible stretch reparent preserves those values and does not cause the error. Both clone sibling indexes are already below their own shades; no lock, shade, clipping, extra node, VM, or sprite change is necessary.

Read-only serialized geometry at logical width1080:

|Node|Current anchor X|Current center X|Correct center X|
|---|---:|---:|---:|
|SkillIcon0|0|303.69232|303.69232|
|SkillIcon1|0|-2.46155|537.53847|
|SkillIcon2|0|-308.61536|771.38464|

All icon centers retain the source vertical offset -1.47693 relative to their frames. `diagnosis.json` retains actual native names, parent/file IDs, sibling ordering, anchors, rectangles and proof at logical widths1080/1200. At width1200 the existing clones are still wrong; with copied frame anchors all three icons stay aligned with their own frames. This is static geometry evidence, not Unity execution or visual acceptance.

The isolated `../skill-anchor.patch` contains:

1. Two lines in Install's clone loop copy `frame.anchorMin/anchorMax` to the new icon, preventing recurrence on future legitimate regeneration.
2. `RepairSkillLayout(bool dryRun)` uses the existing identity guard and PrefabUtility.LoadPrefabContents/SaveAsPrefabAsset/UnloadPrefabContents path to inspect and repair only existing SkillIcon1/2. It copies the corresponding frame anchors and the first icon's source offset, retains hierarchy/sibling order/component/Metadata bindings, saves only when changed, and always unloads contents in finally. No UI runtime, reward transaction, persistence, model, or economic change.
3. Existing authoring worker gains `skill-layout-dry-run` / `skill-layout-install` operations. No separate worker, loader, lifetime, or asset framework.

M should review current source baseline against `manifest.json` and apply only patch hunks, preserving the current formal source and its newline convention. Do not copy the isolated whole-file candidate. M then runs the existing worker request path `client/Library/GameCLI/NextCapabilityBatch/hero-reward-setup.request` with operations in order, archiving each raw result before the next one:

1. `skill-layout-dry-run`: report exactly SkillIcon1/2 changing anchor from(0,0) to(.5,0)/(1,0), with source-preserved positions and existing prefab GUID.
2. `skill-layout-install`: save that native prefab once; verify its `.meta` GUID, object/file IDs, names, hierarchy/sibling order and Metadata references remain unchanged. The intended serialized differences are only the two RectTransform anchor pairs and possible float normalization of their preserved source-offset positions. No YAML edits or complete Install/regeneration are required.
3. `skill-layout-dry-run` again: empty changes proves idempotence. Retain the prefab's after-SHA and current candidate source/config/resource manifest.

The queued request has not been written by B. R currently owns Unity; M coordinates any edit/compile slot and hands a frozen repaired candidate back. Run current formal code/architecture checks, Unity compile and Console as M's normal integration path requires. B's isolated single-file Roslyn/architecture checks both return0 issues; offline311-source compile returns0 errors with existing/reference warnings. Raw input/output, compiler log and fresh stale/559 development drift output are preserved here; no source baseline was refreshed.

Targeted R recheck is visual/layout only: reopen the pending/new138 obtained page at1080×1920 and2400 with actual safe-area input; confirm no skill pixel at either edge, exactly three frames, first skill correct and2/3-star locks intact. Check the restored pending presentation once after full restart because the same defect was visible there. Existing127/138 data parameters and already valid transaction/duplicate/recovery ledger evidence remain valid; this patch changes only resource geometry and authoring source. Another reachable initial-star hero with a different skill sprite is a useful second presentation parameter if R's current input is available; do not re-run the entire chapter chain to synthesize it. R scans the short repaired segments and inspects only any direct doubt, then closes through the original raycast and waits for natural instance/resource cleanup before Console capture.

B only read formal source/prefab bytes and the screenshot and wrote isolated patch/evidence. B did not operate Unity or modify formal assets, source, config, user saves, Metadata, or YAML. Dynamic acceptance and user-save capture/restore remain owned by M/R.
