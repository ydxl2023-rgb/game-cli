# Independent native1080 render-profile review

2026-12-02 Asia/Shanghai. Reviewer acceptance_final4. **Passed for selecting1080×2400 internal rendering with explicitly derived720×1600 comparison output. This is evidence of improved agreement, not recovered device metadata or complete fidelity acceptance.** This increment is purely offline: no Unity call, delivery edit, Assets/config write or functionality rerun. The original final12 independent report is unchanged.

## Original inputs and independent method

Retained source frame244000ms is720×1600. Development captured the same actual map at native720×1600 and native1080×2400; these original PNGs and the source frame are copied byte-for-byte into `original-inputs/`. Input hashes are retained in `input-sha256.json`; all input hashes remain unchanged before/after review. The capture CLI records the actual SetResolution calls, original capture and RuntimeAudit at each size, rather than enlarging a720screenshot and treating it as1080. This review checked those retained calls and image dimensions without invoking them.

`review_offline.py` independently resizes the native1080PNG with bundled Pillow13.0.0 bilinear/bicubic/Lanczos and computes RGB absolute difference, signed directional-gradient difference, median/p90 channel differences and an additional Rec709-luma difference. Four fixed, pre-existing pixel-coordinate ROIs are used: caption(8,428,72,457), tier(10,462,37,478), allItems(8,462,72,646), firstItem(8,462,72,522). No translation search, geometry compensation, color/exposure fitting, sharpening or per-region warp is applied. The supplied comparison.json metrics were also independently reproduced exactly from its supplied derivative images; independently generated derivatives are measured separately.

## Measured result

Values below use this reviewer's own bilinear derivative, not the developer's precomputed metrics.

| Fixed ROI | RGB MAE720→1080-derived | RGB reduction | Signed-gradient MAE720→1080-derived | Luma MAE720→1080-derived |
|---|---|---:|---|---|
| Caption |13.72432→9.66379|29.59%|14.65541→8.88640|10.61634→6.07668|
| Tier ribbon/text |20.86960→15.71759|24.69%|24.99456→19.55147|19.86138→12.56726|
| All three items |10.26605→7.85988|23.44%|10.96414→7.88137|8.79776→5.80638|
| First item |11.11241→8.41762|24.25%|12.39004→8.99113|9.83389→6.43654|

AllItems signed-gradient error improves28.12%; the additional luma error improves34.00%. AllItems channel p90 falls27→18, though median remains5. These independently measured improvements support the render-profile choice beyond simply accepting the development numbers. The source-aligned inspection sheet `independent-fixed-roi-pair.png` was visually inspected: the1080-derived edge/font/icon rasterization is closer to the recorded soft/antialiased source, while residual border, text and color differences remain visible.

Bicubic has slightly lower allItems RGB7.79622/gradient7.71611 than bilinear7.85988/7.88137; bilinear performs better on caption and tier RGB/luma. Lanczos also improves over native720, but allItems RGB8.47611 is worse than bilinear/bicubic. Thus1080's improvement is robust across the three tested filters; no single filter uniformly wins every ROI. Bilinear is a reasonable consistent preview choice, not an identified original device/encoder filter.

Actual RuntimeAudit contains18nodes. Names, active state, text, sprite path, font and font size match across the two real renders. Dividing1080screen corners by1.5 gives maximum absolute difference0.0001397output pixels against720coordinates. This supports a rasterization/resampling explanation for the visual improvement; the comparison did not compensate for changed geometry. There is no support here for further arbitrary position or size changes.

## Scaling and evidence limits

This reviewer used Pillow13.0.0; implementation reports its actual derivative environment as Python3.13.13/Pillow12.3.0, resizing original RGBA directly. Independent bilinear output differs from the supplied bilinear PNG by full-image RGB mean0.04158/max1channel value, and allItems source MAE only0.00011323. Bicubic/Lanczos differences are recorded separately. The original supplied images are never replaced. Six route review images also differ slightly from this build's resampling: RGBA means0.0126–0.0346, maxima1–4; some original route PNGs contain partial alpha, while the map pair used for metrics is fully opaque. These filtering/rounding differences preclude byte-identical derivation claims and do not change the profile conclusion. Exact observed values, Pillow version and initial too-strict derivative assertions are retained in `measurements.json` and `OFFLINE-TOOLS-NOTES.txt`.

The reference is compressed video, not a lossless original UI render. Lower distance can partly favor blur/antialiasing similar to that compression; four small static map ROIs do not establish all-screen fidelity, original1080device metadata, GPU matching, original MSAA/filter settings or equivalence of moving actors/VFX.1080×2400 is a supported preview calibration. Native1080originals must remain separate from visibly labeled720derivatives; a720GPU JPG/video capture is comparison output, not evidence that the underlying render was720. The current project/iris calibration already uses the inferred1080design scale; this review does not authorize rewriting shader geometry merely because output resolution changes.

## Supplementary full-route evidence

Development's `dev-native1080-route` is retained as development runtime evidence. This offline reviewer verified its raw ZIP SHA256 `380b41624963a8cf1bd1c3338fae28cbe0f47072d1cbb018e718a10e6111885e`,1520actual JPGs, final timestamp78.20203s, embedded/external timestamps equality and720×1600capture dimensions. All six original nativePNG SHA256 values match `derived-images.json`; originals are1080×2400, reviews720×1600. The source points, CLI, raw frames and review video remain in the original case directory and are referenced by hashes rather than duplicated/re-encoded here.

The retained development run records actual three dispatches, exactly three native gathering actors, strong v2 wins3/HP65,58,44, return19000/manual19400/duplicate unchanged, Console0 and finally Restore→stop→Play=false/native d4bverify. Those runtime results were not newly rerun or recast as independent runtime acceptance here. The earlier final12 independent current720strong/boundary report remains its own evidence. New1080iris/loading fit is also development evidence and was not re-fitted by this limited offline profile review.

Implementation additionally reports a current1080Boss-object专项 in `dev-native1080-boss-bars`, with692rawframes/35.3666s and ZIP SHA25683d1138d84a371f7b7654018cbe7948c91564d05abcb549754a51ac960cea151: all three live Boss lanes have active large HUD, zero enemy small-bar instances and an active hero small bar; ordinary enemy cases have small bars. This new development test is outside this offline profile review and is not claimed as independently replayed or independently audited here.

Recommendation: use1080×2400 internal rendering for the final visible preview and retain explicit720×1600 comparison exports, with raw nativePNG/capture provenance. Complete attack/hit/VFX, external CurveSampler identity, original village49841recovery and overall goal acceptance remain incomplete. No whole-goal completion is signed by this profile review.
