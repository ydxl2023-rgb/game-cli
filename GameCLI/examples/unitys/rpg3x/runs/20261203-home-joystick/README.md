# Home joystick asset preparation

Source: readonly `D:/Works/rpg3x/master/v0/client/client/Assets/Resources/Widgets/UIFightCopy.prefab` and `UIEndless.prefab`.

Both prefabs use `background` -> `yaogan_03.png` (GUID b661c2aa3d5c46e4fad802b6c8c7c09e), UI rect 260x260; `handle` -> `yaogan_10.png` (GUID 464ea7704fd21764d94faa41a0d62060), UI rect 100x100. Original PNGs copied unchanged without legacy meta files. Manifest includes source and SHA256.

Adaptation: 1080x1920, fixed lower-left joystick center (190,230), bottom margin 100, left margin 60. Full-screen root Container has no Image. Joystick is a 260x260 Container; Background and Handle are centered children. CLI ChooseAnchor infers Joystick (0,0) and children (0.5,0.5), pivot (0.5,0.5).

The installed skill and project extract-visual-ui directories contain no executable scripts. `extract-dom.cjs` is the replacement DOM extractor: reads explicit HTML resolution, DOM geometry and semantic attributes using installed Playwright with Edge; outputs JSON and transparent screenshot. No manually authored visual JSON, prefab YAML, or drawn replacement textures.

```powershell
node 'G:/Works/GameCLI/GameCLI/examples/unitys/rpg3x/runs/20261203-home-joystick/extract-dom.cjs'
$cli = 'G:/Works/GameCLI/GameCLI/examples/unitys/miniwow/client/Library/UnityCLI/UnityCLI.exe'
$project = 'G:/Works/GameCLI/GameCLI/examples/unitys/rpg3x/client'
$run = 'G:/Works/GameCLI/GameCLI/examples/unitys/rpg3x/runs/20261203-home-joystick'
& $cli --project $project --format json ugui UIHomeJoystick --json "$run/HomeJoystick.visual-ui.json" --manifest "$run/asset-manifest.json" --prefab Assets/Data/Widgets/Home/HomeJoystick.prefab --dry-run --no-scene-replace
# Only proceed after no dry-run issues and no Console errors.
& $cli --project $project --format json ugui UIHomeJoystick --json "$run/HomeJoystick.visual-ui.json" --manifest "$run/asset-manifest.json" --prefab Assets/Data/Widgets/Home/HomeJoystick.prefab --no-scene-replace
```

UGUI service ConfigureSpriteImporters handles Sprite/Single import, alpha transparency, mipmaps off and border zero on formal generation; no extra importer helper needed. After CLI: integration helper adds Overlay Canvas, CanvasScaler 1080x1920, GraphicRaycaster and HomeJoystick behavior; bind pad=Joystick and handle=Joystick/Handle. Set Background.raycastTarget=true and Handle.raycastTarget=false. Root/Joystick remain Containers, no full-screen raycast surface. This asset preparation task did not operate Unity or create a prefab; the integration owner performs CLI generation and runtime verification serially.


## Integration and acceptance

HomeWorld owns the overlay lifetime. HomeJoystick owns only transient pointer state; AIMaster and the existing fixed-point navigation/battle/render pipeline drive movement. Joystick axes override keyboard while held; after the dead zone movement uses hero-configured speed, not proportional analog speed. Camera and ground-click input reserve the pad before EventSystem update. Stop requests finish the current safe grid segment.

HomeWorld deduplicates accepted destination cells: repeatedly submitting the same cell previously reset GridCrowd planning every fixed tick and prevented continuous directional movement. Stop, Input replacement and disposal clear the cached destination.

After ugui generation, compile and invoke HomeJoystickSetup.Bind through Library/HomeJoystickBind.request. It adds Canvas/Scaler/Raycaster/control components, serializes existing node references, and binds the prefab to Home; it does not create UI nodes. Do not regenerate the prefab without rebinding.

CodeVerify: 21 production/related files, 0 errors, 4 review notices (three existing nullable-input guards; one editor-only authoring lookup). Architecture: 0 issues. The authoring lookup is outside runtime and writes serialized references.

Home navigation disables long smoothed reservation segments so manual stopping completes only the adjacent grid edge. The shared pathfinder default and other scenes remain unchanged. Pointer capture/release events cancel stale routes even for a sub-tick tap.

The desktop automation drag API was observed to deliver mouse-down and mouse-up at the end coordinate in the same location, so that action is NOT accepted as a real held-drag test. pointer-trace.txt proves an actual click on the pad hits Background, sets axis to (0.80,-0.02), and resets on release. Held drag, multi-pointer and lifecycle cases use Unity PointerEventData; physical mobile touch is not tested. mouse-drag-result.json is diagnostic output from the rejected automation drag, not acceptance evidence.

Final result: unity-result.txt PASS ALL, including sub-tick cancellation with adjacent-edge stopping. Independent review: acceptance.md. Final compilation succeeds and final-console.json reports zero errors. HomeJoystickProbe.cs.txt is archived outside Assets; no probe runs in the delivered product. home-joystick.png is the actual Game View screenshot (editor viewport capture, not a 1080x1920 export). Unity was returned to Edit Mode. No commit/push was requested or performed.
