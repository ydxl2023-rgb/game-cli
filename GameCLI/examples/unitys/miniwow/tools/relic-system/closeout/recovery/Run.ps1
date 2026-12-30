param([string]$EditorData="D:/Program Files/Unity 2022.3.61f1/Editor/Data")
$ErrorActionPreference='Stop'
$client=(Resolve-Path "$PSScriptRoot/../../../../client").Path
$tools=(Resolve-Path "$PSScriptRoot/../../..").Path
$base="$client/Library/GameCLI/RelicSystem"
$assembly=(Resolve-Path -LiteralPath (Get-Content "$base/build-location-final.txt")).Path
$runtime="$EditorData/MonoBleedingEdge"
$engine="$EditorData/Managed/UnityEngine"
$json=(Resolve-Path "$client/Library/PackageCache/com.unity.nuget.newtonsoft-json@*/Runtime").Path
$root=(New-Item -ItemType Directory -Path "$base/recovery-$([guid]::NewGuid().ToString('N'))").FullName
Write-Output $root
$old=@($env:MINIWOW_SAVE_DIR,$env:MONO_PATH,$env:PATH)
try {
    $env:MINIWOW_SAVE_DIR=Join-Path $root checkpoint
    $env:MONO_PATH="$assembly;$json;$engine;$EditorData/Managed"
    $env:PATH="$assembly;$runtime/EmbedRuntime;$env:PATH"
    $refs=@("$runtime/lib/mono/4.5/Facades/netstandard.dll","$json/Newtonsoft.Json.dll","$assembly/Assembly-CSharp.dll",
        "$assembly/Oathx.Sql.dll","$assembly/Oathx.Core.dll","$assembly/Oathx.Entity.dll","$engine/UnityEngine.CoreModule.dll") |
        ForEach-Object {"/r:$_"}
    $sources=(Get-ChildItem "$tools/relic-system/storage" -Filter 'Relic*Checks.cs').FullName
    & "$runtime/bin/mono.exe" "$runtime/lib/mono/4.5/csc.exe" /nologo /optimize+ /main:Recovery "/out:$root/recovery.exe" @refs @sources "$PSScriptRoot/Recovery.cs"
    if($LASTEXITCODE){throw "Probe compilation failed"}
    $source="$client/Library/GameCLI/Continuous/MW052-R3-113/20261218-100904-685f45d3"
    $prior=Get-Content -Raw -LiteralPath "$source/restoration.json" | ConvertFrom-Json
    if(!$prior.exactNamespace -or !$prior.exactTyped -or $prior.backupActive){throw "Incomplete parent run"}
    $hash="7ca1b0071c681e95d7a79cfb157aabdeecdb8f8a103ca5706cc3f7e4698cdf55"
    python -B "$tools/save-db/save_db.py" stage "$source/checkpoints/00021.json" $env:MINIWOW_SAVE_DIR $hash | Set-Content "$root/provenance.json"
    if($LASTEXITCODE){throw "Unverified input"}
    python -B "$PSScriptRoot/supervise.py" $runtime $root $assembly "$source/checkpoints/00021.json"
    if($LASTEXITCODE){throw "Recovery probe failed"}
} finally {
    $env:MINIWOW_SAVE_DIR,$env:MONO_PATH,$env:PATH=$old
}
