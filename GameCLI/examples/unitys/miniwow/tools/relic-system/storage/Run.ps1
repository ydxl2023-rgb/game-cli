param([switch]$Arena, [switch]$Economy, [switch]$Assisted, [switch]$Checkpoint, [Parameter(Mandatory)][string]$AssemblyPath, [string]$EditorData="D:/Program Files/Unity 2022.3.61f1/Editor/Data")
$ErrorActionPreference = "Stop"
$assembly = (Resolve-Path -LiteralPath $AssemblyPath).Path
$client = (Resolve-Path "$PSScriptRoot/../../../client").Path
$runtime = "$EditorData/MonoBleedingEdge"
$engine = "$EditorData/Managed/UnityEngine"
$json = (Resolve-Path "$client/Library/PackageCache/com.unity.nuget.newtonsoft-json@*/Runtime").Path
$root = "$client/Library/GameCLI/RelicSystem/storage-$([guid]::NewGuid().ToString('N'))"
New-Item -ItemType Directory -Path $root | Out-Null
Write-Output $root
$old = @($env:MINIWOW_SAVE_DIR,$env:MONO_PATH,$env:PATH)
try {
    $env:MINIWOW_SAVE_DIR = $root
    $env:MONO_PATH = "$assembly;$json;$engine;$EditorData/Managed"
    $env:PATH = "$assembly;$runtime/EmbedRuntime;$env:PATH"
    $refs = @("$runtime/lib/mono/4.5/Facades/netstandard.dll","$json/Newtonsoft.Json.dll","$assembly/Assembly-CSharp.dll",
        "$assembly/Oathx.Sql.dll","$assembly/Oathx.Core.dll","$assembly/Oathx.Entity.dll","$engine/UnityEngine.CoreModule.dll") |
        ForEach-Object {"/r:$_"}
    & "$runtime/bin/mono.exe" "$runtime/lib/mono/4.5/csc.exe" /nologo /optimize+ "/out:$assembly/relic-check.exe" @refs "$PSScriptRoot/RelicStorageChecks.cs" "$PSScriptRoot/RelicCatalogChecks.cs" "$PSScriptRoot/RelicCheckpointChecks.cs" "$PSScriptRoot/RelicArenaChecks.cs"
    if ($LASTEXITCODE) { throw "Probe compilation failed" }
    $phases = @("start","resume","catalog")
    if ($Checkpoint -or $Assisted -or $Economy -or $Arena) {
        $source = "$client/Library/GameCLI/Continuous/MW052-R3-113/20261218-100904-685f45d3"
        $prior = Get-Content -Raw -LiteralPath "$source/restoration.json" | ConvertFrom-Json
        if (!$prior.exactNamespace -or !$prior.exactTyped -or $prior.backupActive) { throw "Incomplete parent run" }
        $hash = "7ca1b0071c681e95d7a79cfb157aabdeecdb8f8a103ca5706cc3f7e4698cdf55"
        $env:MINIWOW_SAVE_DIR = "$root/checkpoint"
        python -B "$PSScriptRoot/../../save-db/save_db.py" stage "$source/checkpoints/00021.json" `
            $env:MINIWOW_SAVE_DIR $hash | Set-Content "$root/provenance.json"
        if ($LASTEXITCODE) { throw "Unverified input" }
        $phases = @("checkpoint","claim","reopen","resonance","cooldown")
        if ($Arena) { $phases = @("arena-before","arena-after","arena-level","arena-star","arena-set","arena-reset","arena-reopen") }
        if ($Economy) { $phases = @("economy","economy-resume") }
        if ($Assisted) { $phases = @("assisted","stars","star-reopen") }
    }
    foreach ($phase in $phases) {
        if ($phase -eq "catalog") {
            $env:MINIWOW_SAVE_DIR = (New-Item -ItemType Directory "$root/catalog").FullName
        }
        python -B "$PSScriptRoot/../../save-db/mono64.py" $runtime "$assembly/relic-check.exe" $phase "$client/Assets/Data/Jsons/Excels" "$PSScriptRoot/../probabilities.csv" 2>&1 |
            Tee-Object -FilePath "$root/$phase.log"
        if ($LASTEXITCODE) { throw "Storage check failed in $phase" }
    }
} finally {
    $env:MINIWOW_SAVE_DIR,$env:MONO_PATH,$env:PATH = $old
}
