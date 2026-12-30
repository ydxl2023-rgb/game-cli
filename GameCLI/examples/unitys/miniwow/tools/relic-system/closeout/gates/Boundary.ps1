param([string]$EditorData="D:/Program Files/Unity 2022.3.61f1/Editor/Data")
$ErrorActionPreference='Stop'
$client=(Resolve-Path "$PSScriptRoot/../../../../client").Path
$tools=(Resolve-Path "$PSScriptRoot/../../..").Path
$base="$client/Library/GameCLI/RelicSystem"
$assembly=(Resolve-Path -LiteralPath (Get-Content "$base/build-location-final.txt")).Path
$runtime="$EditorData/MonoBleedingEdge"
$engine="$EditorData/Managed/UnityEngine"
$json=(Resolve-Path "$client/Library/PackageCache/com.unity.nuget.newtonsoft-json@*/Runtime").Path
$root="$base/calendar-$([guid]::NewGuid().ToString('N'))"
New-Item -ItemType Directory -Path $root|Out-Null
Write-Output $root
$old=@($env:MINIWOW_SAVE_DIR,$env:MONO_PATH,$env:PATH)
try {
    $env:MINIWOW_SAVE_DIR="$root/checkpoint"
    $env:MONO_PATH="$assembly;$json;$engine;$EditorData/Managed"
    $env:PATH="$assembly;$runtime/EmbedRuntime;$env:PATH"
    $refs=@("$runtime/lib/mono/4.5/Facades/netstandard.dll","$json/Newtonsoft.Json.dll","$assembly/Assembly-CSharp.dll",
        "$assembly/Oathx.Sql.dll","$assembly/Oathx.Core.dll","$assembly/Oathx.Entity.dll","$engine/UnityEngine.CoreModule.dll") |
        ForEach-Object {"/r:$_"}
    $sources=(Get-ChildItem "$tools/relic-system/storage" -Filter 'Relic*Checks.cs').FullName
    & "$runtime/bin/mono.exe" "$runtime/lib/mono/4.5/csc.exe" /nologo /optimize+ /main:BoundaryRunner "/out:$root/calendar.exe" @refs @sources "$PSScriptRoot/Boundaries.cs"
    if ($LASTEXITCODE) {throw 'calendar checks failed to compile'}
    python -B "$tools/save-db/mono64.py" $runtime "$root/calendar.exe" "$client/Assets/Data/Jsons/Excels" "$base/window-20261230-134737-b895d7/ledger-1.json" 2>&1 | Tee-Object "$root/check.log"
    if ($LASTEXITCODE) {throw 'calendar checks failed'}
} finally {
    $env:MINIWOW_SAVE_DIR,$env:MONO_PATH,$env:PATH=$old
}
