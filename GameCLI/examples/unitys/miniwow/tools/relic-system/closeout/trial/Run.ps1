param([string]$EditorData="D:/Program Files/Unity 2022.3.61f1/Editor/Data",[string]$ContinueRoot,[string[]]$Phases=@("ready","award","paid-reopen","last","expired","expired-reopen","paid-end","mixed","mixed-end","milestones","postdraw","rollback","day2","day3"))
$ErrorActionPreference='Stop'
$client=(Resolve-Path "$PSScriptRoot/../../../../client").Path
$tools=(Resolve-Path "$PSScriptRoot/../../..").Path
$base="$client/Library/GameCLI/RelicSystem"
$assembly=(Resolve-Path -LiteralPath (Get-Content "$base/build-location-final.txt")).Path
$runtime="$EditorData/MonoBleedingEdge"
$engine="$EditorData/Managed/UnityEngine"
$json=(Resolve-Path "$client/Library/PackageCache/com.unity.nuget.newtonsoft-json@*/Runtime").Path
if($ContinueRoot){
    $root=(Resolve-Path -LiteralPath $ContinueRoot).Path
    if((Split-Path -Parent $root) -ne (Resolve-Path $base).Path -or (Split-Path -Leaf $root) -notmatch '^trial-[a-f0-9]{32}$'){throw "Invalid workspace"}
} else {
    $root="$base/trial-$([guid]::NewGuid().ToString('N'))"
    New-Item -ItemType Directory -Path $root|Out-Null
}
Write-Output $root
$old=@($env:MINIWOW_SAVE_DIR,$env:MONO_PATH,$env:PATH)
try {
    $env:MONO_PATH="$assembly;$json;$engine;$EditorData/Managed"
    $env:PATH="$assembly;$runtime/EmbedRuntime;$env:PATH"
    $refs=@("$runtime/lib/mono/4.5/Facades/netstandard.dll","$json/Newtonsoft.Json.dll","$assembly/Assembly-CSharp.dll",
        "$assembly/Oathx.Sql.dll","$assembly/Oathx.Core.dll","$assembly/Oathx.Entity.dll","$engine/UnityEngine.CoreModule.dll") |
        ForEach-Object {"/r:$_"}
    $sources=(Get-ChildItem "$tools/relic-system/storage" -Filter 'Relic*Checks.cs').FullName
    & "$runtime/bin/mono.exe" "$runtime/lib/mono/4.5/csc.exe" /nologo /optimize+ /main:TrialChecks "/out:$root/trial.exe" @refs @sources "$PSScriptRoot/TrialChecks.cs"
    if($LASTEXITCODE){throw "Probe compilation failed"}
    foreach($phase in $Phases){
        $mode=switch($phase){'paid-reopen'{'award'} 'expired-reopen'{'expired'} default{$phase}}
        if($mode -notin 'ready','award','last','expired','mixed','mixed-end','paid-end','milestones','postdraw','rollback','day2','day3'){throw 'Unknown phase'}
        if($mode -eq $phase){
            python -B "$PSScriptRoot/stage.py" $root $mode
            if($LASTEXITCODE){throw "Stage failed"}
        }
        $env:MINIWOW_SAVE_DIR="$root/$mode"
        python -B "$tools/save-db/mono64.py" $runtime "$root/trial.exe" "$client/Assets/Data/Jsons/Excels" "$root" $phase 2>&1 |
            Tee-Object -FilePath "$root/$phase.log"
        if($LASTEXITCODE){throw "Trial check failed in $phase"}
    }
} finally {
    $env:MINIWOW_SAVE_DIR,$env:MONO_PATH,$env:PATH=$old
}
