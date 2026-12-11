# Independent final4 map footer acceptance

2026-12-01. Executed by `acceptance_final4`, distinct from the implementing root agent, under the battle acceptance skill. No delivery code or Assets were edited. This is a targeted pass for the footer delta, not acceptance of whole-goal visual equivalence.

## Candidate and scope

Frozen input: `exact/CANDIDATE-native-final4.json`,1118files, manifestSHA256 `539a77ba976f3e96e814484019822e07836474f1d6e638bc877442e8f7ea1a26`. Initial independent verification found0missing/changed files. The runtime tests and final native guard completed before handback at11:33:51UTC. An offline hash after handback found only `config/propBlacksmith.xlsx` changed; root confirmed that its next InitialStar implementation began at11:36:12UTC, after handback. The remaining1117files still match. This later development is not included in the footer pass.

Source expectations come from original ExploreMapPage child/transition data and CommonButtonBig controller/font/color records, rather than the authored prefab's values. The original bottom relation, root pivot and end scales produce return-arrow center(60,1529), size81.2×67.2 and region-button center(360,1520.5), size238×94.35 at720×1600. The map overrides color page2 but not the default single-line page0; its title uses HanYiJingKai46before the parent's0.85scale, white text and outline(125,18,18).

## Passed

- Two actual map openings followed by real raycast `CloseClick`, including reopening a fresh page instance. Runtime screen dimensions were actually720×1600. Live world-corner measurements match both expected screen rectangles and centers within0.00002pixels; return scale0.7 and region scale0.85 remain intact at rest.
- The delivered caption uses font asset `hanyijingkai.ttf`, Unity font size69 (=46×1.5), white color, original red outline and native outline distance(3,-3) before parent scaling. Actual `controls-stable-0.png` and `controls-stable-1.png` show the corrected footer.
- Twenty live observations across two entrances were independently compared to the original time/duration/BackOut26 curves. Close starts at0.5seconds with duration0.208333343; region starts at0.416666687 with duration0.291666687. Maximum absolute scale error across40values is0.001018, consistent with the native clip's120Hz linear samples. Early return-arrow samples are inactive and zero-scale; its final scale stays0.7. See `source-ease-comparison.json` and the unmodified per-cycle telemetry.
- Console errors0 after the route. The test's finally restored the exact Backup fingerprint and polled Play=false at11:28:27UTC.
- Original capture retained80GPU-readback JPGs over4.069031seconds, original timestamps and ZIP. The raw JPG orientation is vertically inverted; the viewing MP4 applies vflip, and the independently captured stable PNGs are upright. Hashes are in `sha256.json`.

## Prior failed harness attempt retained

The earlier sibling `independent-final4-controls` attempt failed before reaching the map: `TaskClick` did not exist. Its initial Diagnose already showed Home with NativeGathering, while Prepare's documented contract stages preferences before login; reusing that active scene did not create the expected clean Task UI. The old raw output, four-frame capture index and first-attempt screenshot remain untouched. This retry used the existing edit-mode `open-app` request, then the actual normal login/fixture route. The same frozen delivery passed. The earlier attempt is incomplete evidence of footer behavior, not a footer product failure.

## Native preference protection and visible handback

The pre-test native village was already `d4b1d23779b3a37441ad6070d44cc677`, not the older known fixture `e7112d3b7eff94e9d9a95e68cc476108` and not the lost original `49841f5a727cf0ffe56ae3693dec06ed`. Independent structural comparison found26differences:24optional isBoss fields, one additional committed fight receipt (3→4), and a different lastFight.attemptId. Gold, tasks and other fields were unchanged. The cause of that prior extra committed match is unknown; neither user action nor callback leakage is asserted.

The complete native pre-test bytes and the previous managed backup are retained. With root's explicit instruction to preserve existing committed state, both old e711 archives remained unchanged and a new d4b checkpoint was created in two paths only after every Editor process exited. Before creating it, all three native values were byte-for-byte equal to the pre-test observation; no restoration was needed. A separate Python process verified the new checkpoint and its mirror:

- `client/Library/MW024Guard/native-d4b-final4-20261201.json`
- `tools/first-battle/fidelity/exact/guard/native-d4b-final4-20261201.json`
- New archiveSHA256 `53322bb25d81684f2500ad55692834724f3941ca84f58793d1dc601923cc0635`.
- Old e711 archiveSHA256 remains `5d700305bd13e3997ed89dc9b6c630613267e325d0ac7412b2e908b841580e05` in both copies.

SID, registry path, native names/types, source observation and creation time are recorded in `native-checkpoint-provenance.json`. `final-external-guard.json` and the raw independent subprocess output retain verification. No original-account recovery is claimed.

After root informed the user, the Editor was exited normally for that guard, then reopened with WindowStyle Normal. Computer Use initialization returned `Module not found: @oai/sky`, so the established native Win32 fallback restored and verified its actual window: PID66324, HWND3018960, visible=true, foreground=true, bounds[-8,-8,1928,1048]. Actual CLI Play=false at11:33:51UTC; Play was not automatically started. Ownership returned to root immediately; no further Unity operations occurred during report preparation.

## Limits

This pass covers the two footer controls at the reference aspect ratio. It does not claim all-aspect layout support, full map world exploration-state/stamina heads, local star projection or frame-identical combat VFX. The earlier full-flow/Boss/MapCell reports remain separately versioned evidence. Overall exact-reproduction goal remains incomplete.
