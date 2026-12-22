param([string]$EditorData='D:/Program Files/Unity 2022.3.61f1/Editor/Data', [ValidatePattern('^[a-zA-Z0-9_-]+$')][string]$Variant='delivery')
$ErrorActionPreference='Stop'

$originalLocation = Get-Location
$originalEnvironment = @{}
foreach($key in "MINIWOW_SAVE_DIR","MONO_PATH","PATH","MW_LATE"){
    $originalEnvironment[$key] = [Environment]::GetEnvironmentVariable($key)
}
try {
    Set-Location "$PSScriptRoot/../../client"
    $work=(Resolve-Path Library/MW-DB-20261222).Path
    $assembly="$work/$Variant"
    $out=(New-Item -Type Directory "$work/check-$([DateTime]::Now.ToString('yyyyMMdd-HHmmss'))").FullName
    $json=(Resolve-Path Library/PackageCache/com.unity.nuget.newtonsoft-json@*/Runtime).Path
    $engine="$EditorData/Managed/UnityEngine"
    $runtime="$EditorData/MonoBleedingEdge"
    $env:MONO_PATH="$assembly;$json;$engine;$EditorData/Managed"
    $env:PATH="$assembly;$env:PATH"
    $refs=@("$runtime/lib/mono/4.5/Facades/netstandard.dll","$json/Newtonsoft.Json.dll","$assembly/Assembly-CSharp.dll","$assembly/Oathx.Sql.dll","$assembly/Oathx.Core.dll","$assembly/Oathx.Entity.dll","$engine/UnityEngine.CoreModule.dll")|ForEach-Object {"/r:$_"}
    & "$runtime/bin/mono.exe" "$runtime/lib/mono/4.5/csc.exe" /nologo /optimize+ "/out:$out/check.exe" @refs "$PSScriptRoot/StoreChecks.cs"
    if($LASTEXITCODE){throw 'compile failed'}
    function Invoke-StoreCheck($name,$mode){
     $env:MINIWOW_SAVE_DIR=(New-Item -ItemType Directory "$out/$name" -Force).FullName
     python -B "$PSScriptRoot/../save-db/mono64.py" $runtime "$out/check.exe" $mode 2>&1 | Tee-Object -FilePath "$out/$name-$mode-$([DateTime]::UtcNow.Ticks).log" | Select-Object -Last 12
     if($mode -eq "crash" -and $LASTEXITCODE -eq 23){return}
     if($LASTEXITCODE){throw "$name $mode failed $out"}
    }
    Invoke-StoreCheck blank empty
    New-Item -Type Directory "$out/livecopy"|Out-Null
    Copy-Item "$work/*.json" "$out/livecopy"
    Set-Content "$out/livecopy/home.homeentity.opening.txt" 15 -NoNewline
    Invoke-StoreCheck livecopy test
    Invoke-StoreCheck livecopy crash
    Invoke-StoreCheck livecopy compare
    python -c "import sqlite3,sys;db=sqlite3.connect(sys.argv[1]);db.executescript('DROP INDEX task_order; PRAGMA user_version=1;');db.close()" "$out/livecopy/miniwow.db"
    Invoke-StoreCheck livecopy compare
    New-Item -Type Directory "$out/invalid"|Out-Null
    Set-Content "$out/invalid/home.homeentity.village.json" '{'
    Invoke-StoreCheck invalid reject
    if(Test-Path "$out/invalid/miniwow.db"){throw 'published invalid archive'}
    Copy-Item "$out/livecopy/*.json","$out/livecopy/*.txt" "$out/invalid"
    Invoke-StoreCheck invalid compare
    python -c "import sqlite3,sys;db=sqlite3.connect(sys.argv[1]);db.executescript('DELETE FROM village;');db.close()" "$out/invalid/miniwow.db"
    Invoke-StoreCheck invalid reject
    Write-Output $out
} finally {
    foreach($key in $originalEnvironment.Keys){
        [Environment]::SetEnvironmentVariable($key, $originalEnvironment[$key])
    }
    Set-Location -LiteralPath $originalLocation.Path
}
