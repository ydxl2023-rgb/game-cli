param([Parameter(Mandatory)][ValidatePattern('^[a-f0-9]{32}$')][string]$Build, [string]$EditorData="D:/Program Files/Unity 2022.3.61f1/Editor/Data")
$ErrorActionPreference="Stop"
$client=(Resolve-Path "$PSScriptRoot/../../../client").Path
$tools=(Resolve-Path "$PSScriptRoot/../..").Path
$base="$client/Library/GameCLI/Side81/mono"
$inputRoot="$base/$Build"
$assembly=(Resolve-Path "$inputRoot/bin").Path
$runtime="$EditorData/MonoBleedingEdge"
$engine="$EditorData/Managed/UnityEngine"
$json=(Resolve-Path "$client/Library/PackageCache/com.unity.nuget.newtonsoft-json@*/Runtime").Path
$root="$base/fault-$([guid]::NewGuid().ToString('N'))"
New-Item -ItemType Directory -Path $root | Out-Null
Write-Output $root
$old=@($env:MINIWOW_SAVE_DIR,$env:MONO_PATH,$env:PATH)
try {
    Get-FileHash "$assembly/Assembly-CSharp.dll","$PSScriptRoot/Checks.cs","$PSScriptRoot/Run.ps1" |Export-Csv "$root/hashes.csv" -NoTypeInformation
    Import-Csv "$inputRoot/sources.csv" |Where-Object { $_.Hash -ne (Get-FileHash $_.Path).Hash } |Export-Csv "$root/drift.csv" -NoTypeInformation
    $env:MONO_PATH="$assembly;$json;$engine;$EditorData/Managed"
    $env:PATH="$assembly;$runtime/EmbedRuntime;$env:PATH"
    $refs=@("$runtime/lib/mono/4.5/Facades/netstandard.dll","$json/Newtonsoft.Json.dll","$assembly/Assembly-CSharp.dll",
        "$assembly/Oathx.Sql.dll","$assembly/Oathx.Widget.dll","$assembly/Oathx.Core.dll","$assembly/Oathx.Entity.dll","$engine/UnityEngine.CoreModule.dll") |
        ForEach-Object {"/r:$_"}
    $sources=(Get-ChildItem "$tools/relic-system/storage" -Filter 'Relic*Checks.cs').FullName
    Copy-Item "$PSScriptRoot/Checks.cs" $root
    & "$runtime/bin/mono.exe" "$runtime/lib/mono/4.5/csc.exe" /nologo /optimize+ /main:FaultChecks "/out:$root/checks.exe" @refs @sources "$root/Checks.cs"
    if($LASTEXITCODE){throw "Probe compilation failed"}
    $source="$client/Library/GameCLI/Continuous/DFIX500-R1/20261218-070402-394e7b8c"
    $prior=Get-Content -Raw -LiteralPath "$source/restoration.json" | ConvertFrom-Json
    if(!$prior.exactNamespace -or !$prior.exactTyped -or $prior.backupActive){throw "Incomplete parent run"}
    $hash="827faa6a75c55b1f48a2453ad8e4d1631ed8b465f4b9ba910f4e8624d6bf80fa"
    python -B "$tools/save-db/save_db.py" stage "$source/checkpoints/00009.json" "$root/old" $hash | Set-Content "$root/provenance.json"
    if($LASTEXITCODE){throw "Unverified input"}
    $gear="$base/a9bb73b8790e41168969bddaa1f88dc9/checkpoint"
    $lock=[IO.File]::Open("$gear/miniwow.db.owner",'Open','Read','None')
    try {
        if(Get-ChildItem "$gear/miniwow.db-*"){throw "Sidecar exists"}
        if((Get-FileHash "$gear/miniwow.db").Hash -ne 'D0AFC3FB8E70BC4249DA1132FB9FA03E3E390033673BAC08B3DE803B271C2690'){throw "Unverified gear input"}
        New-Item -ItemType Directory "$root/gear" |Out-Null
        Copy-Item "$gear/miniwow.db","$gear/miniwow.db.initialized" "$root/gear"
        Get-FileHash "$gear/miniwow.db","$root/gear/miniwow.db" |Export-Csv "$root/gear.csv" -NoTypeInformation
    } finally { $lock.Dispose() }
    foreach($phase in 'old','old-reopen','gear','gear-reopen'){
        $env:MINIWOW_SAVE_DIR="$root/$($phase.Split('-')[0])"
        python -B "$tools/save-db/mono64.py" $runtime "$root/checks.exe" "$client/Assets/Data/Jsons/Excels" "$root" $phase 2>&1 |
            Tee-Object -FilePath "$root/$phase.log"
        if($LASTEXITCODE){throw "Check failed in $phase"}
    }
} finally {
    $env:MINIWOW_SAVE_DIR,$env:MONO_PATH,$env:PATH=$old
}
