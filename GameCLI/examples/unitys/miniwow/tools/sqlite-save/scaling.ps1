param([string]$EditorData='D:/Program Files/Unity 2022.3.61f1/Editor/Data')
$ErrorActionPreference='Stop'

$originalLocation = Get-Location
$originalEnvironment = @{}
foreach($key in "MINIWOW_SAVE_DIR","MONO_PATH","PATH","MW_LATE"){
    $originalEnvironment[$key] = [Environment]::GetEnvironmentVariable($key)
}
try {
    Set-Location "$PSScriptRoot/../../client"
    $work=(Resolve-Path Library/MW-DB-20261222).Path
    $assembly="$work/after"
    $out=(New-Item -Type Directory "$work/check-$([DateTime]::Now.ToString('yyyyMMdd-HHmmss'))").FullName
    $json=(Resolve-Path Library/PackageCache/com.unity.nuget.newtonsoft-json@*/Runtime).Path
    $engine="$EditorData/Managed/UnityEngine"
    $runtime="$EditorData/MonoBleedingEdge"
    $env:MONO_PATH="$assembly;$json;$engine;$EditorData/Managed"
    $env:PATH="$assembly;$env:PATH"
    $refs=@("$runtime/lib/mono/4.5/Facades/netstandard.dll","$json/Newtonsoft.Json.dll","$assembly/Assembly-CSharp.dll","$assembly/Oathx.Sql.dll","$assembly/Oathx.Core.dll","$assembly/Oathx.Entity.dll","$engine/UnityEngine.CoreModule.dll")|ForEach-Object {"/r:$_"}
    & "$runtime/bin/mono.exe" "$runtime/lib/mono/4.5/csc.exe" /nologo /optimize+ "/out:$out/check.exe" @refs "$PSScriptRoot/StoreChecks.cs"
    if($LASTEXITCODE){throw 'compile failed'}
    foreach($case in 'chaptersA/chapter-1','check-20261222-171244/livecopy','statesA/healing','chaptersA/chapter-113'){
     $dest=New-Item -ItemType Directory "$out/$(Split-Path $case -Leaf)"
     $env:MINIWOW_SAVE_DIR=$dest.FullName
     python -B -c "import sqlite3,sys,pathlib;s=sqlite3.connect(pathlib.Path(sys.argv[1]).resolve().as_uri() + '?mode=ro', uri=True);t=sqlite3.connect(sys.argv[2]);s.backup(t);t.close();s.close()" "$work/$case/miniwow.db" "$dest/miniwow.db"
     if($LASTEXITCODE){throw 'backup'}
     $log="$out/$(Split-Path $case -Leaf)-scaling.log"
     python -B "$PSScriptRoot/../save-db/mono64.py" $runtime "$out/check.exe" probe 2>&1 |Tee-Object -FilePath $log |Select-Object -Last 2
     if($LASTEXITCODE){throw "failed $log"}
     Copy-Item $log "$PSScriptRoot/../../outputs/sqlite-save/"
     if($case.EndsWith("livecopy")){
         $extra = New-Item -Type Directory "$dest/extra"
         Copy-Item "$work/chaptersA/chapter-113/*.json","$work/chaptersA/chapter-113/*.txt" $extra
         $log="$out/retained-scaling.log"
         python -B "$PSScriptRoot/../save-db/mono64.py" $runtime "$out/check.exe" retained 2>&1 |Tee-Object -FilePath $log |Select-Object -Last 2
         if($LASTEXITCODE){throw "failed $log"}
         Copy-Item $log "$PSScriptRoot/../../outputs/sqlite-save/"
     }
    }
    Write-Output $out
} finally {
    foreach($key in $originalEnvironment.Keys){
        [Environment]::SetEnvironmentVariable($key, $originalEnvironment[$key])
    }
    Set-Location -LiteralPath $originalLocation.Path
}
