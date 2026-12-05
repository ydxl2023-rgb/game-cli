# Run only with the target Unity Editor bridge ready and no Console errors.
$ErrorActionPreference = 'Stop'
$cli = 'G:/Works/GameCLI/GameCLI/examples/unitys/miniwow/client/Library/UnityCLI/UnityCLI.exe'
$project = 'G:/Works/GameCLI/GameCLI/examples/unitys/rpg3x/client'
$run = $PSScriptRoot
& $cli --project $project --format json ugui UIHomeJoystick --json "$run/HomeJoystick.visual-ui.json" --manifest "$run/asset-manifest.json" --prefab Assets/Data/Widgets/Home/HomeJoystick.prefab --dry-run --no-scene-replace
# Inspect dry-run issues before manually running the formal command below.
# & $cli --project $project --format json ugui UIHomeJoystick --json "$run/HomeJoystick.visual-ui.json" --manifest "$run/asset-manifest.json" --prefab Assets/Data/Widgets/Home/HomeJoystick.prefab --no-scene-replace
