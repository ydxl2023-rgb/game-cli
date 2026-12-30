param([string]$EditorData="D:/Program Files/Unity 2022.3.61f1/Editor/Data",
      [string[]]$Phases=@("day1","day2","day3","day4","expired","land","cheer","cheer-reopen","seal","seal-reopen","land-deliver","land-reopen"))
$ErrorActionPreference='Stop'
$tools=(Resolve-Path "$PSScriptRoot/../..").Path
$client=(Resolve-Path "$tools/../client").Path
$assembly=(Resolve-Path -LiteralPath (Get-Content "$client/Library/GameCLI/RelicSystem/build-location-final.txt")).Path
$runtime="$EditorData/MonoBleedingEdge"
$engine="$EditorData/Managed/UnityEngine"
$json=(Resolve-Path "$client/Library/PackageCache/com.unity.nuget.newtonsoft-json@*/Runtime").Path
$root="$client/Library/GameCLI/MW080Business/$([guid]::NewGuid().ToString('N'))"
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
    python -B "$PSScriptRoot/stage.py" $root
    if($LASTEXITCODE){throw "Staging failed"}
    foreach($phase in $Phases){
        if($phase -notin 'day1','day2','day3','day4','expired','land','land-deliver','land-reopen','seal','seal-reopen','cheer','cheer-reopen'){throw 'Unknown phase'}
        $mode=$phase.Split('-')[0]
        $env:MINIWOW_SAVE_DIR="$root/$mode"
        python -B "$tools/save-db/mono64.py" $runtime "$root/check.exe" "$client/Assets/Data/Jsons/Excels" "$root" $phase 2>&1 |
            Tee-Object -FilePath "$root/$phase.log"
        if($LASTEXITCODE){throw "Check failed in $phase"}
    }
} finally {
    $env:MINIWOW_SAVE_DIR,$env:MONO_PATH,$env:PATH=$old
}
