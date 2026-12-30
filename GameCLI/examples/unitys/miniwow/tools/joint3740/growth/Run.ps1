param([string]$EditorData="D:/Program Files/Unity 2022.3.61f1/Editor/Data",[string]$Parent="original",
    [ValidateSet("land","statue","arena","recruit","gather","boxes","reopen","low","last","expired","sealed","notify","interruption","harvest","tower","tier")]
    [string]$Mode="land")
$ErrorActionPreference='Stop'
$tools=(Resolve-Path "$PSScriptRoot/../..").Path
$client=(Resolve-Path "$tools/../client").Path
$assembly=(Resolve-Path "$client/Library/MW-DB-20261222/TrialOrder20261230").Path
$runtime="$EditorData/MonoBleedingEdge"
$engine="$EditorData/Managed/UnityEngine"
$json=(Resolve-Path "$client/Library/PackageCache/com.unity.nuget.newtonsoft-json@*/Runtime").Path
$root="$client/Library/GameCLI/TrialBusiness/$([guid]::NewGuid().ToString('N'))"
New-Item -ItemType Directory -Path $root | Out-Null
Write-Output $root
$old=@($env:MINIWOW_SAVE_DIR,$env:MONO_PATH,$env:PATH)
try {
    $env:MONO_PATH="$assembly;$json;$engine;$EditorData/Managed"
    $env:PATH="$assembly;$runtime/EmbedRuntime;$env:PATH"
    Get-FileHash "$assembly/Assembly-CSharp.dll","$PSScriptRoot/Checks.cs","$PSScriptRoot/stage.py" |
        ConvertTo-Json | Set-Content "$root/hashes.json"
    $refs=@("$runtime/lib/mono/4.5/Facades/netstandard.dll","$json/Newtonsoft.Json.dll","$assembly/Assembly-CSharp.dll",
        "$assembly/Oathx.Sql.dll","$assembly/Oathx.Core.dll","$assembly/Oathx.Entity.dll","$engine/UnityEngine.CoreModule.dll") |
        ForEach-Object {"/r:$_"}
    $sources=(Get-ChildItem "$tools/relic-system/storage" -Filter 'Relic*Checks.cs').FullName
    & "$runtime/bin/mono.exe" "$runtime/lib/mono/4.5/csc.exe" /nologo /optimize+ /main:BusinessChecks "/out:$root/check.exe" @refs @sources "$PSScriptRoot/Checks.cs"
    if($LASTEXITCODE){throw "Probe compilation failed"}
    python -B "$PSScriptRoot/stage.py" $root $Parent $Mode
    if($LASTEXITCODE){throw "Staging failed"}
    foreach($phase in @($Mode)){


        $env:MINIWOW_SAVE_DIR="$root/branch"
        python -B "$tools/save-db/mono64.py" $runtime "$root/check.exe" "$client/Assets/Data/Jsons/Excels" "$root" $phase 2>&1 |
            Tee-Object -FilePath "$root/$phase.log"
        if($LASTEXITCODE){throw "Check failed in $phase"}
    }
} finally {
    $env:MINIWOW_SAVE_DIR,$env:MONO_PATH,$env:PATH=$old
}







