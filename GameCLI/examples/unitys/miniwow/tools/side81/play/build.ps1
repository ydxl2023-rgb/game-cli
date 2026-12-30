# Build the existing raycast driver with the two equipment selectors needed here.
$ErrorActionPreference = 'Stop'
Push-Location "$PSScriptRoot/../../.."
try {
    $mono = 'D:/Program Files/Unity 2022.3.61f1/Editor/Data/MonoBleedingEdge'
    $out = 'client/Library/GameCLI/Side81'
    New-Item -ItemType Directory -Force $out | Out-Null
    $probe = Get-Content tools/continuous-01-14/MiniwowPointerProbe.cs -Raw
    $key = '            case VMHomeEntry entry: return entry.entryId;'
    $match = '            if (widget.GetType().Name == owner && (identity == 0 || Key(model) == identity))'
    if ($probe.Split($match).Length -ne 2 -or $probe.Split($key).Length -ne 2) { throw 'Pointer source has changed' }
    $gear = @"
            if (model is VMHeroGear && widget.GetType().Name == owner)
            {
                var slot = Array.IndexOf(new[] { "Weapon", "Armor", "Ring" }, ((Component)widget).name) + 1;
                if (slot == identity && slot != 0)
                {
                    result["gearSlot"] = slot;
                    matchedOwner = true;
                }
            }

"@
    $src = $probe.Replace('MiniwowPointerProbe', 'SideBusinessPointer').Replace($match, $gear + $match)
    $src.Replace($key, "            case VMHeroCard card: return card.heroId;`n$key") | Set-Content "$out/SideBusinessPointer.cs"
    & "$mono/bin/mono.exe" "$mono/lib/mono/4.5/csc.exe" /nologo /target:library "/out:$out/SideBusinessPointer.dll" "@client/Library/GameCLI/RelicSystem/probe.rsp" "$out/SideBusinessPointer.cs"
    if ($LASTEXITCODE) { throw 'Side pointer compilation failed' }
    Get-FileHash "$out/SideBusinessPointer.cs","$out/SideBusinessPointer.dll"
} finally {
    Pop-Location
}
