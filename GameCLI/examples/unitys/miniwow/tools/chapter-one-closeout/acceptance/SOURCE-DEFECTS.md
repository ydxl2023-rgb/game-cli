# Preliminary independent source findings

2026-12-02. Findings are based on current source and serialized files during development, not frozen runtime acceptance. No Unity, Registry or ADB calls were made. Defects are returned to root; reviewer does not edit delivery.

Latest source reread: root addressed S01 using existing HomeScene gatheringPresentation queried through HomeRuntime and HomeSystem.RefreshWorldMarkerCover; S02 now excludes decoded loader.fill4 from preserveAspect; S03 now waits for native binding before formal Metadata generation. These source changes await frozen current runtime/authoring acceptance. The original findings below are retained as the problem definitions, not assertions that the latest source still contains them.

## S01: the battle-entry facility claim still hides passive gathering markers

Priority P1. `BattleEntrySystem.OnOpen` fires `HomeFacilityPresentationChanged { systemId=10011, visible=true }`. `HomeSystem.OnFacilityPresentationChanged` adds10011 to `facilityPages` and invokes `UIHomeHospitalEntry.ShowFacility(facilityPages.Count>0)`. `BattleEntrySystem.OnGather` closes only UIBattleEntry and creates FightRuntime; it does not release the10011 facility claim. `OnBattleGatheringStarted` relies on that retained claim to focus the real gathering scene.

Consequently, UIHomeHospitalEntry's `facilityVisible` remains true during gathering. Both its title visibility and `RefreshHospitalMarkers` require `!facilityVisible`, so removing `AcceptsInput` from passive visibility does not close the original defect. Keep the scene/input ownership and disable interactive entrances, but distinguish the map covering the world from the gathering showing that same world. Verify town→map→gather→cancel/return, including failed loading and immediate reentry, with actual marker visibility and input state.

## S02: revenue coin loader uses the wrong fill rule

Priority P2. `MiniwowBuildingMarkerSetup.BuildMarker` sets preserveAspect for every `kind=4` child. Original BuildingResTipsBubble/Icon is154x157 with childscale0.5 and loader.fill4 (ScaleFree), whereas the imported big_gold image is104x100. The current native Image preserves its aspect and paints154x148.0769 inside the154x157 rectangle. After childscale0.5 and markerscale1.5, the painted height is111.0577 instead of117.75, a6.6923 canvas-unit difference.

Map the decoded loader fill/alignment instead of equating all loaders to Scale. The people icon's fill1 (Scale) is correctly aspect-preserved; its top-left pivot makes the target Image preserve top-left alignment, as verified against the installed Unity Image.PreserveSpriteAspectRatio implementation.

## S03: full hospital reconstruction orders Metadata before the new target nodes

Priority P1 for the production reconstruction path. `tools/hospital-ui/design.py` still generates an entry tree without HospitalPeopleCount/HospitalRevenueCount. `install.ps1` performs UGUI creation and widget-metadata dry-run/write for the13-field VM before writing bind.request. `MiniwowHospitalSetup.Poll` eventually calls MiniwowBuildingMarkerSetup.Apply, which creates those targets but does not regenerate Metadata. The current existing prefab's13 bindings are correct because root ran a separate metadata update; this does not prove the full reconstruction path.

Ensure target creation precedes formal Metadata generation, or formally regenerate after marker authoring. Dry-run must report all13 targets before the write. Then repeat the actual production path and validate no missing references or changed binding identity.

## Source-backed checks that match

- Original title root(.5,1), pivotAsAnchor=true correctly becomes UGUI(.5,0); retained root100x29 and text child(4,-2)/92x32 are consistent. The nonrotating text's false anchor pivot can use an equivalent top-left rectangle; do not confuse the component root pivot with its child.
- Original rotated revenue background has pivot(.16,1,false). The current unscaled size-times-pivot positional compensation is consistent with retained FairyGUI GObject.HandlePositionChanged, then the Y and rotation directions are converted for UGUI.
- Scene hospitalPeopleAnchor points to fileID1393869221, the actual hospital PeopleBubble with local(-33.22,37.01,-3.01), and the revenue projection adds original worldY1.5. The title separately uses the Bubble mount and worldY−.5.
- VM fields are appended after the original11 without reordering. Current13 Metadata field names match all13 VM fields, and the appended targets point to the intended Text components. Readonly geometry/hash evidence is in marker-static-audit.json; it is not a runtime or generated-assembly inspection.
- Patient count reads the real single-hero Healing state, stored revenue reads the existing hospitalRevenue ledger, and the new marker graphics disable raycastTarget. No constant50 was introduced.
- Task successor is explicit source data, only1→2. Advance checks all current receipts, uses existing validated OpenChapter and preserves earlier tasks. InstallTasks now also migrates already-claimed old chapter1 before opening UI. Actual migration/reward/restore evidence remains required.
- Protection derives GameCLI/Miniwow from current project settings. Current verify now additionally checks archived identity/company/product and exact three native value names, superseding the earlier requested hardening. It does not restore historical namespaces.

## Additional async display boundary

Source-only gap, not yet reproduced: if a facility-cover notification occurs before UIHomeHospitalEntry is loaded, its TryGetWidget branch cannot apply visibility. OnHospitalEntryOpened currently binds the scene and refreshes village data but does not apply RefreshWorldMarkerCover. A delayed entry load after opening map/interior may therefore begin with default facilityVisible=false and show markers through a covering page. Root was asked to apply the existing current-cover query in the actual opened callback and validate this ordering. No new ownership flag or counter is needed.
