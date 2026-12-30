param([string]$EditorData="D:/Program Files/Unity 2022.3.61f1/Editor/Data", [string]$ReuseBuild, [string]$Gear, [switch]$Poor)
$ErrorActionPreference='Stop'
$client=(Resolve-Path "$PSScriptRoot/../../../client").Path
$tools=(Resolve-Path "$PSScriptRoot/../..").Path
$runtime="$EditorData/MonoBleedingEdge"
$engine="$EditorData/Managed/UnityEngine"
$json=(Resolve-Path "$client/Library/PackageCache/com.unity.nuget.newtonsoft-json@*/Runtime").Path
$relative="Library/GameCLI/Side81/mono/$([guid]::NewGuid().ToString('N'))"
$root="$client/$relative"
New-Item -ItemType Directory -Path $root|Out-Null
Write-Output $root
$old=@($env:MINIWOW_SAVE_DIR,$env:MONO_PATH,$env:PATH)
Push-Location $client
try {
    $env:MINIWOW_SAVE_DIR="$root/checkpoint"
    $assembly="$root/bin"
    if($ReuseBuild){
        $assembly=(Resolve-Path -LiteralPath "$client/Library/GameCLI/Side81/mono/$ReuseBuild/bin").Path
    } else {
        New-Item -ItemType Directory -Path $assembly|Out-Null
        Copy-Item Library/ScriptAssemblies/*.dll $assembly
        Copy-Item LocalPackages/com.oathx.sql/Plugins/x86_64/sqlite3.dll $assembly
        Move-Item -LiteralPath "$assembly/Assembly-CSharp.dll" -Destination "$root/Assembly-CSharp.EditorInput.dll"
        $rsp=Get-Content Library/Bee/artifacts/1300b0aE.dag/Assembly-CSharp.rsp|Where-Object {$_ -notmatch '^-(refout|out):|^"Assets/Scripts/'}
        $rsp += @("-out:$relative/bin/Assembly-CSharp.dll",'-define:MINIWOW_OFFLINE')
        $sources=Get-ChildItem Assets/Scripts -Recurse -Filter *.cs
        $sources|Get-FileHash|Export-Csv -NoTypeInformation "$root/sources.csv"
        $rsp += $sources|ForEach-Object { '"'+$_.FullName+'"' }
        $rsp | Set-Content "$root/runtime.rsp"
        & "$EditorData/NetCoreRuntime/dotnet.exe" "$EditorData/DotNetSdkRoslyn/csc.dll" "@$root/runtime.rsp" | Tee-Object "$root/compile.log" | Select-String 'error CS'
        if($LASTEXITCODE){throw 'Offline compilation failed'}
        Get-FileHash "$root/Assembly-CSharp.EditorInput.dll","$assembly/*.dll" |Export-Csv -NoTypeInformation "$root/assembly.csv"
    }
    $assembly| Set-Content "$root/build.txt"
    $env:MONO_PATH="$assembly;$json;$engine;$EditorData/Managed"
    $env:PATH="$assembly;$runtime/EmbedRuntime;$env:PATH"
    $refs=@("$runtime/lib/mono/4.5/Facades/netstandard.dll","$json/Newtonsoft.Json.dll","$assembly/Assembly-CSharp.dll",
        "$assembly/Oathx.Sql.dll","$assembly/Oathx.Widget.dll","$assembly/Oathx.Core.dll","$assembly/Oathx.Entity.dll","$engine/UnityEngine.CoreModule.dll") |
        ForEach-Object {"/r:$_"}
    $sources=(Get-ChildItem "$tools/relic-system/storage" -Filter 'Relic*Checks.cs').FullName
    Copy-Item "$PSScriptRoot/SideChecks.cs" $root
    & "$runtime/bin/mono.exe" "$runtime/lib/mono/4.5/csc.exe" /nologo /optimize+ /main:SideChecks "/out:$root/checks.exe" @refs @sources "$root/SideChecks.cs"
    if($LASTEXITCODE){throw "Probe compilation failed"}
    $source="$client/Library/GameCLI/Continuous/DFIX500-R1/20261218-070402-394e7b8c"
    $prior=Get-Content -Raw -LiteralPath "$source/restoration.json" | ConvertFrom-Json
    if(!$prior.exactNamespace -or !$prior.exactTyped -or $prior.backupActive){throw "Incomplete parent run"}
    $hash="827faa6a75c55b1f48a2453ad8e4d1631ed8b465f4b9ba910f4e8624d6bf80fa"
    python -B "$tools/save-db/save_db.py" stage "$source/checkpoints/00009.json" $env:MINIWOW_SAVE_DIR $hash | Set-Content "$root/provenance.json"
    if($LASTEXITCODE){throw "Unverified input"}
    if(!$Poor){
        python -B "$PSScriptRoot/supply.py" $root $Gear | Set-Content "$root/resource-delta.json"
        if($LASTEXITCODE){throw "Unverified staged supply"}
    }
    $phases=if($Poor){@('issue','poor','balance')}elseif($Gear){@('gear','placement')}else{@('issue','business','claim','reopen')}
    foreach($phase in $phases){
        python -B "$tools/save-db/mono64.py" $runtime "$root/checks.exe" "$client/Assets/Data/Jsons/Excels" "$root" $phase 2>&1 |
            Tee-Object -FilePath "$root/$phase.log"
        if($LASTEXITCODE){throw "Check failed in $phase"}
    }
} finally {
    Pop-Location
    $env:MINIWOW_SAVE_DIR,$env:MONO_PATH,$env:PATH=$old
}
