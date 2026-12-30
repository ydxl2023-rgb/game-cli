$ErrorActionPreference = 'Stop'
$engine = 'D:/Program Files/Unity 2022.3.61f1/Editor/Data'
$mono = "$engine/MonoBleedingEdge"
$scripts = 'client/Library/ScriptAssemblies'
$folder = "client/Library/GameCLI/RelicSystem"
$refs = @("$mono/lib/mono/4.5/Facades/netstandard.dll","$engine/Managed/UnityEditor.dll",
    (Resolve-Path 'client/Library/PackageCache/com.unity.nuget.newtonsoft-json@*/Runtime/Newtonsoft.Json.dll').Path)
$refs += (Get-ChildItem "$engine/Managed/UnityEngine" -Filter '*.dll').FullName
$refs += (Get-ChildItem $scripts -Filter '*.dll').FullName
$arguments = $refs | ForEach-Object { '/r:"' + $_ + '"' }
$arguments | Set-Content "$folder/probe.rsp"
$pointer = Get-Content tools/continuous-01-14/MiniwowPointerProbe.cs -Raw
$pointer = $pointer.Replace('MiniwowPointerProbe','RelicReviewPointer').Replace('case VMHomeEntry entry:',"case VMRelicAlbumSet set: return set.id;`n            case VMRelicAlbumCard relic: return relic.id;`n            case VMHomeEntry entry:")
Set-Content "$folder/RelicReviewPointer.cs" $pointer
& "$mono/bin/mono.exe" "$mono/lib/mono/4.5/csc.exe" /nologo /target:library /optimize+ "/out:$folder/RelicReviewV2.dll" "@$folder/probe.rsp" "$folder/RelicReviewPointer.cs" tools/relic-system/RelicWindowProbe.cs
if ($LASTEXITCODE) { throw 'Probe compilation failed' }
foreach ($probe in @('RelicSafePreview','RelicStarSupply')) {
    $source = if ($probe -eq 'RelicStarSupply') { 'RelicSupplyProbe' } else { $probe }
    & "$mono/bin/mono.exe" "$mono/lib/mono/4.5/csc.exe" /nologo /target:library "/out:$folder/$probe.dll" "@$folder/probe.rsp" "tools/relic-system/$source.cs"
    if ($LASTEXITCODE) { throw "$probe compilation failed" }
}

foreach ($probe in @('RelicGestures','RelicGuideTrace','RelicFragmentFixture','RelicSliderStars')) {
    $source = if ($probe -eq 'RelicSliderStars') { 'RelicSupplyProbe' } else { "closeout/$probe" }
    & "$mono/bin/mono.exe" "$mono/lib/mono/4.5/csc.exe" /nologo /target:library "/out:$folder/$probe.dll" "@$folder/probe.rsp" "tools/relic-system/$source.cs"
    if ($LASTEXITCODE) { throw "$probe compilation failed" }
}
