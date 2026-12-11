# Candidate08 independent D05 return

R `/root/reviewer`, 2026-12-10. Frozen manifest SHA256 `00f910778603d121bf339db98feffbcd4741906f68d320155370cdb8431fb237`.

## D05 — Actual continent-map root and overlay are zero-size

Independent real run `20261210-153822-party-explore-early` used the byte-preserved actual sanctuary continuation and made eight food batches through the real Inn recipe controls. The corrected `RegionLabel` native pointer succeeded and opened `UIExploreBigMap`. Area1 through Area10 all projected to the same screen center `(540,960)`; Area2's real raycast hit Area10 first. The current Console recorded18 errors: `ExploreBigMapView.UpdateSelectionEffect` line286 passed NaN/−Infinity into `ViewportToWorldPoint`; line291 tried to assign NaN scale to the original selection effect. The guard stopped the run before region2 selection. No death/revival chain is signed.

Minimal protected diagnosis `20261210-154507-party-explore-early` confirmed actual geometry at frame113, viewport1080×1920:

| Actual Rect | Local rect width×height | Screen corners |
| --- | --- | --- |
| UISystem/dialog layer | 1080×1920 | full `(0,0)..(1080,1920)` |
| UIExploreBigMap root | 0×0 | all `(540,960)` |
| WorldMapSurface | 0×0 | all `(540,960)` |
| AreaMounts | 0×0 | all `(540,960)` |
| SafeArea | 0×0 | all `(540,960)` |

The raw actual values are in `actual-bigmap-page-roots.json`, including ancestor transforms, root/RawImage rectangles, world and screen values. `007-actual-bigmap-native-page.json` retains all actual button/text bounds. Both diagnosis and original run preserve closed window-recording manifests and original Console; the optional standalone GPU PNG did not complete before the Console guard interrupted its wait and is not claimed as evidence.

The current source divides by `overlay.rect.width/height`; the native values explain the invalid projection and coincident mounts. The ordinary page-root assembly/layout must supply a real nonzero installed viewport. A minimum clamp hiding the denominator does not restore original region locations or input.

## Required affected-scope review

Review the original `Page`-authored BigMap, Cloud, Level, Tips, Preview, Horn and HornReward roots together, including actual 1920/2400/representative safe-area bounds, top raycasts and close/cancel cleanup. Keep actual parent consumers: LevelTips borrows Level's root Canvas/Raycaster; HornReward borrows Horn; Preview borrows the existing Battle map. Removing their required Canvas/Raycaster indiscriminately would break the existing static-background contract. Do not repair product implementation through acceptance tools.

## Scope and restoration

The D04 region-entry Graphic fix is independently confirmed: the original native RegionLabel click was accepted and opened the actual BigMap. Actual food production is separate valid economic evidence; the title of the following recorded segment is not proof that region2 or death occurred.

Both runs ended through normal finally with candidate08 all8074 files unchanged, loaded execution sources unchanged, latest native7 exact, activeBackup=false and Editor Stopped/unpaused/no transition. Independent after-diagnosis audit confirms typed3 and both mirrors exact, canonical `f021ae3ab8c68df71f03b77b498327aaa8553fae93be0edb4ff921ad0a217928`. Original025628 remains preserved. R formally returns the Editor lease to development for D05; remaining functional/UI criteria and full-system signatures stay unsigned.
