param([switch]$Resonance,[string]$EditorData="D:/Program Files/Unity 2022.3.61f1/Editor/Data")
$ErrorActionPreference='Stop'
$client=(Resolve-Path "$PSScriptRoot/../../../../client").Path
$tools=(Resolve-Path "$PSScriptRoot/../../..").Path
$base="$client/Library/GameCLI/RelicSystem"
$assembly=(Resolve-Path -LiteralPath (Get-Content "$base/build-location-final.txt")).Path
$runtime="$EditorData/MonoBleedingEdge"
$engine="$EditorData/Managed/UnityEngine"
$json=(Resolve-Path "$client/Library/PackageCache/com.unity.nuget.newtonsoft-json@*/Runtime").Path
$root="$base/gates-$([guid]::NewGuid().ToString('N'))"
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
    & "$runtime/bin/mono.exe" "$runtime/lib/mono/4.5/csc.exe" /nologo /optimize+ /main:GateChecks "/out:$root/gates.exe" @refs @sources "$PSScriptRoot/GateChecks.cs"
    if($LASTEXITCODE){throw "Probe compilation failed"}
    $source="$client/Library/GameCLI/Continuous/DFIX500-R1/20261218-070402-394e7b8c"
    $prior=Get-Content -Raw -LiteralPath "$source/restoration.json" | ConvertFrom-Json
    if(!$prior.exactNamespace -or !$prior.exactTyped -or $prior.backupActive){throw "Incomplete parent run"}
    $hash="827faa6a75c55b1f48a2453ad8e4d1631ed8b465f4b9ba910f4e8624d6bf80fa"
    if ($Resonance) {
        $original="$base/gates-054d4e18408d4aad85848d768f327f8e/checkpoint"
        python -B "$PSScriptRoot/duplicate.py" $original $env:MINIWOW_SAVE_DIR | Set-Content "$root/provenance.json"
        $phases=@('resonance','verify')
    } else {
        python -B "$tools/save-db/save_db.py" stage "$source/checkpoints/00009.json" $env:MINIWOW_SAVE_DIR $hash | Set-Content "$root/provenance.json"
        $phases=@('battle','reopen')
    }
    if($LASTEXITCODE){throw "Unverified input"}
    foreach($phase in $phases){
        python -B "$tools/save-db/mono64.py" $runtime "$root/gates.exe" "$client/Assets/Data/Jsons/Excels" "$root" $phase 2>&1 |
            Tee-Object -FilePath "$root/$phase.log"
        if($LASTEXITCODE){throw "Gates check failed in $phase"}
    }
} finally {
    $env:MINIWOW_SAVE_DIR,$env:MONO_PATH,$env:PATH=$old
}
