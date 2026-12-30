param([string]$EditorData="D:/Program Files/Unity 2022.3.61f1/Editor/Data")
$ErrorActionPreference='Stop'
$tools=(Resolve-Path "$PSScriptRoot/../..").Path
$client=(Resolve-Path "$tools/../client").Path
$assembly="$client/Library/MW-DB-20261222/Joint3740Daily_20261230_1636"
$runtime="$EditorData/MonoBleedingEdge"
$engine="$EditorData/Managed/UnityEngine"
$json=(Resolve-Path "$client/Library/PackageCache/com.unity.nuget.newtonsoft-json@*/Runtime").Path
$root="$client/Library/GameCLI/Joint3740Daily/$([guid]::NewGuid().ToString('N'))"
New-Item -ItemType Directory -Path $root | Out-Null
Write-Output $root
$old=@($env:MINIWOW_SAVE_DIR,$env:MONO_PATH,$env:PATH)
try {
    $env:MONO_PATH="$assembly;$json;$engine;$EditorData/Managed"
    $env:PATH="$client/LocalPackages/com.oathx.sql/Plugins/x86_64;$assembly;$runtime/EmbedRuntime;$env:PATH"
    $sha=(Get-FileHash "$assembly/Assembly-CSharp.dll").Hash
    Get-FileHash "$assembly/Assembly-CSharp.dll","$PSScriptRoot/Checks.cs","$PSScriptRoot/stage.py" |
        ConvertTo-Json | Set-Content "$root/hashes.json"
    $refs=@("$runtime/lib/mono/4.5/Facades/netstandard.dll","$json/Newtonsoft.Json.dll","$assembly/Assembly-CSharp.dll",
        "$assembly/Oathx.Sql.dll","$assembly/Oathx.Core.dll","$assembly/Oathx.Entity.dll","$engine/UnityEngine.CoreModule.dll") |
        ForEach-Object {"/r:$_"}
    $sources=(Get-ChildItem "$tools/relic-system/storage" -Filter 'Relic*Checks.cs').FullName
    & "$runtime/bin/mono.exe" "$runtime/lib/mono/4.5/csc.exe" /nologo /optimize+ /main:DailyChecks "/out:$root/check.exe" @refs @sources "$PSScriptRoot/Checks.cs"
    if($LASTEXITCODE){throw "Probe compilation failed"}
    python -B "$PSScriptRoot/stage.py" $root
    if($LASTEXITCODE){throw "Staging failed"}
    foreach($phase in 'draw','draw-reopen','gather','gather-reopen','cheer','cheer-reopen','first','first-reopen','later','later-reopen','last','last-reopen','midnight','midnight-reopen','second','second-reopen'){
        $env:MINIWOW_SAVE_DIR="$root/$($phase.Split('-')[0])"
        python -B "$tools/save-db/mono64.py" $runtime "$root/check.exe" "$client/Assets/Data/Jsons/Excels" "$root" $phase 2>&1 |
            Tee-Object -FilePath "$root/$phase.log"
        if($LASTEXITCODE){throw "Check failed in $phase"}
        if((Get-FileHash "$assembly/Assembly-CSharp.dll").Hash -ne $sha){throw "Assembly changed during check"}
    }
} finally {
    $env:MINIWOW_SAVE_DIR,$env:MONO_PATH,$env:PATH=$old
}
