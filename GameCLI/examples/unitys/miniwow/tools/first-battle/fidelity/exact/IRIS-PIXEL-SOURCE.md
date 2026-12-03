# Iris pixel-scale and event-phase discrepancy

2026-12-02 00:14 Asia/Shanghai. Offline analysis while final11 independent reviewer owns Unity/Assets/config. No delivery mutation or Unity operation.

## Direct evidence and retained method

New deep original-video inspection covers253.8–257.8seconds, sixteen samples with timestamp index in `D:/sv_client/game-cli/.ai-debug/video-analysis/参考视频/deep/20261201-232020/`. The full-resolution source frames255.393/255.924/256.050 are retained there. The unmasked reference baseline uses255.393; current input is the original real-three-dispatch recording dev-map-dispatch-1, unmodified raw GPU JPGs with their original elapsed timestamps and documented vertical flip.

`fit_iris.py` reads only these original/current files, never Unity. For static scene pixels it computes black-overlay alpha from luminance ratio, rejects color changes/overlays, inverts the original smoothstep and robustly fits circle center, radius and **edge width independently**. The original GLSL supplies a200native-pixel soft edge and radius=(screenHeight+200)-progress*(screenHeight+400). Initial fixed200width fits were poor for the source, so they are preserved as rejected/assumption diagnostics. Free-width fits reduce source median radial residual from about12pixels to1.1–1.3pixels. The corrected successful diagnostic, source button crop/PTS log, old invalid-duration FFmpeg failure and earlier fits are retained under iris-fit/.

| Frame | Fitted center, top-left pixels | Edge width | Median radial residual |
|---|---|---|---|
| Source255.924 |575.64,588.97|131.82|1.09|
| Source256.050 |575.54,589.00|132.04|1.28|
| Current27.435495|575.71,588.83|200.13|0.80|
| Current27.585460|575.22,589.05|200.42|0.99|

These are estimates from compressed video/JPG, not direct source GPU uniforms. Large p90 outliers include moving actors/effects and nonstatic background. The consistent center and edge estimates across two separate radii are useful evidence; they are not proof that every source pixel or frame is identical.

The source effect's measured edge is approximately two-thirds of the current one. An original1080x2400render downscaled to720x1600would turn the original200native-pixel edge into133.33video pixels, consistent with the measured132within compression/fitting error. **1080x2400is an inference, not recovered device metadata.** The source video metadata itself remains720x1600. Therefore matching the Editor backbuffer to the encoded video dimensions alone does not establish matching source Shader pixel units. The current port copied the200constant at the720output resolution and has a concretely wider visible edge.

## Event timing evidence

Native source-frame crops around departure show the button disappearing in[254.181000,254.195578]seconds. Source fitted iris zero-progress origin is255.2357–255.2484, implying approximately1.040–1.067seconds after that visible click transition. Current CLI/capture clocks and fitted pixels imply0.9822seconds after click. Current metadata has roughly one JPG frame/CLI boundary uncertainty; source frame/camera/compression also bound precision. The measured difference is approximately60–80ms, not a claim of submillisecond equality.

Actual original `BuildingGameMode.EnterGroupBattle` executes three sequential party loops: jump at speed1.5, await1/3second with UniTask cancellation, then actual MoveTo(BattlePoint,speed3). After the third await, ShowView(ScreenFocusPage), await1second, dispose circle effects and enter Dungeon. `UIScreenFocusView` starts progress0 and advances Time.deltaTime to1. The source sequential waits resume on update frames; current TickGather uses direct marchTime thresholds0,1/3,2/3 and1second, with the entire first frame delta immediately counted after a mid-frame click. That mechanism can explain a frame-sized cumulative difference; merely matching the literal1/3 does not reproduce the visible sequence at the source frame cadence.

Current TickGather additionally returns finished at2.5seconds, whereas the source client calls Dungeon after its three awaits plus1second. Real source loading afterward is asynchronous. The current half-second extra hold has no newly established original-source justification in this study; assess the reference black/loading phase explicitly, rather than silently counting this as the same mechanism or changing it without checking later scene fade/loading evidence.

## Concrete next repair and validation

After independent ownership returns, preserve the original Shader formula while adapting native pixel units to the source-to-video resolution ratio;133.33output edge pixels is supported by this reference and the project1080design width, but the resolution inference must remain disclosed. Prefer a serialized/authored source-resolution conversion over replacing the Shader curve with an unrelated vignette.

Advance source party jump/run/iris transitions through their original sequential wait/continuation mechanism, with an explicit presentation clock and source-cadence handling where necessary, rather than assuming the fixed normalized schedule proves equality. Validate actual jump/run/iris onsets from a fresh recording and refit the current effect at at least two radii. Preserve input frames, timestamps, fit residuals and any remaining timing limits. Do not mark the visual goal complete merely because the static shader program matches.

## Implemented correction and current development measurements

2026-12-02 01:07 Asia/Shanghai. PortalIris retains the original200pixel formula in a1080pixel source coordinate space, converting output pixels into that space. The1080render width remains a calibration supported by the fit and project design, not recovered device metadata. Original three party waits are sequential coroutine continuations; the first frame's entire dt is no longer charged to a global march counter.

Independent source inspection additionally found UIManager.ShowViewAwait's queued view mutex and LoadPackage's queued package mutex on the first ScreenFocus open with Main cached. OpenScreenFocus preserves those two Update boundaries in parallel to BuildingGameMode's independent one-second wait. It is not a fixed50millisecond sleep. The existing TickGather presentation tick starts progress on a subsequent update. Unity coroutine phase versus the missing original custom PlayerLoop phase remains a disclosed port boundary; no universal source-cache equivalence is claimed. Per-attempt prefab destruction owns cancellation of these coroutines.

Source SceneManager.EnterSingleScene waits for actual resources and calls UILoadingFadeOutView.FadeOut(1). The product creates its actual local rooms before the same one-second linear reveal. Its pre-load black hold1.34seconds is explicitly calibrated from this recording's absent original network/asset latency. It is not a recovered server or source constant. calibrate_loading.py retains native-PTS static header crops: onset257.5797/duration0.9857seconds; relative source click onset3.384–3.399seconds.

The final source/geometry version's full dev-map-items-transition-3 recording has1540originalframes/77.81896seconds; rawZIP SHAabf7739a35e5d060873d101f26ca5ff37813bb71bcbc58d4d30d50a26c2b4138. It again passed3wins65/58/44, settlement19000, return19000, manual19400, duplicate19400 and Console0, followed by Restore/stop/native d4b equality. The MP4 is a viewing copy; originalframes/timestamps remain intact.

iris-fit-dev-map-items-transition-3/fit.json measures center(575.715,588.793)/(575.745,588.794), edge133.35/133.43pixels and relative start1.04960/1.04965seconds at two radii. The source start1.040–1.067range contains the current result. Current loading onset3.4047/duration0.9704seconds differs from source by roughly one video frame, within the actual source/JPG/CLI clock precision. This is measured phase agreement, not a claim that compressed pixels are identical. Independent runtime/visual acceptance remains outstanding.
