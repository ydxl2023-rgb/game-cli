# Map / outcome follow-up source review

2026-12-01. Independent acceptance reviewer, read-only delivery inspection while developer owned Unity. No Play, compile, prefab authoring, or delivery edits were performed by this reviewer during this follow-up. This is source review, not a new frozen-candidate runtime pass.

Reviewed `MiniwowBattleMapSetup.Install`, `Group`, `AddCurve`, `Ease`, `InstallRoster`; `UIBattleEntry.Active` / `ShowStage`; `BattleMapRosterView.Show`; `BattlePassageView.ShowOutcome` / `TickOutcome` / `SetOpacity`; actual target `UIWidget.Active`.

Mechanism observed:

- Original `ExploreMapPage.anim` transition is explicitly converted into legacy native AnimationClip tracks. Current bindings contain 39 source items across 14 displayed-control groups. Twenty items belonging to ten absent source controls are listed separately, rather than falsely claiming all 59 source items are displayed by the product.
- Position is computed as the authored target final position plus source position delta, 1.5 design units per source pixel, with inverted Y. Scale is normalized to the source final scale to retain the product's authored final geometry. New full-screen groups retain original child world rectangles when reparenting; BG and BossLayer use original centered scaling pivots. These mapping choices require actual same-event frame comparison; their existence alone is not a geometry pass.
- Source ease 5 evaluates QuadOut, ease 26 evaluates BackOut. ShotBg retains source alpha 0→0, source activation window and custom 201-sample curve; its invisibility is not in itself a new defect.
- Active calls the actual base widget activation, stops the previous clip, then plays the named entrance. Parent VM state is on MapVisible/MapControlsVisible; animation controls descendants and does not animate those parent active flags. Closing the stage detail changes the footer parent state, not the entrance clip. No direct parent-VM/animation conflict found in the reviewed bindings.
- Outcome alpha is reset by `TickOutcome(0)` and then uses `.9 * QuadOut(elapsed/.20833334)` before the optional quest-ribbon early return, covering defeats or completed/claimed quest states as well. SetOpacity preserves the existing RGB tint. Runtime still needs to establish that the backdrop composition behind this alpha matches the source.
- Roster projection now reads actual `GetHeroIds()` and displays occupied/empty state, matching names and configured levels. It no longer projects only two fixed faces. Profession/star decorations and real world-state head presentation are not implemented by this code; initial selection is fixed to slot 0. This is still a partial restoration of DispatchButton/HeroHeadPro.

Returned and corrected during inspection: original `Group` implementation moved existing groups to the parent's last sibling on every subsequent Install, because all named children were already inside the group. Developer changed this to retain the existing group sibling and added explicit source-child ordering. Reviewed corrected source resolves that identified ordering cause; actual repeated-Install equality remains unverified here.

Remaining runtime acceptance: first frame and complete .84-second map entrance, stage-detail open/close after clip completion and during entrance, three-owned-hero roster badges/name placement, map layer ordering, full outcome .208-second fade with both win and loss, and unchanged final functional/protection matrix. No overall acceptance is granted.

Reviewed source SHA-256 at inspection:

| File | SHA-256 |
| --- | --- |
| MiniwowBattleMapSetup.cs | 52dbf8ce9b2201157463bedb180d882380960dd7f8df302022a773880ca78f83 |
| UIBattleEntry.cs | ee18c6110ef9ded06b14112f974232b433e25c98d34756da542519d5b22c76c4 |
| BattleMapRosterView.cs | a67242437396e2c5f9cfece21ffbf4f9cfda6b1f597e26ca55abd81fab49b142 |
| BattlePassageView.cs | 7b669bb5bdc359abc98253a51bbe2caf06958033764bc4eec9d1c5fe4726e175 |

Development source drift check was rerun and remains stale. No baseline was refreshed and no stale document conclusion was treated as proof of current framework behavior.
