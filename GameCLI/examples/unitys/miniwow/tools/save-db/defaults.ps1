param([Parameter(Mandatory)] [string]$Run, [Parameter(Mandatory)] [string]$Case,
      [string]$EditorData='D:/Program Files/Unity 2022.3.61f1/Editor/Data')
$ErrorActionPreference='Stop'
if ($Run -notmatch '^[a-zA-Z0-9]+$' -or $Case -notmatch '^[a-zA-Z0-9-]+$') { throw 'Invalid case path' }
$client=(Resolve-Path "$PSScriptRoot/../../client").Path
$work="$client/Library/MW-DB-20261222"
$assembly="$work/after"
$json=(Resolve-Path "$client/Library/PackageCache/com.unity.nuget.newtonsoft-json@*/Runtime").Path
$engine="$EditorData/Managed/UnityEngine"
$runtime="$EditorData/MonoBleedingEdge"
$old = @($env:MONO_PATH, $env:PATH, $env:MINIWOW_SAVE_DIR)
try {
    $env:MINIWOW_SAVE_DIR=(Resolve-Path "$work/$Run/$Case").Path
    $env:MONO_PATH="$assembly;$json;$engine;$EditorData/Managed"
    $env:PATH="$assembly;$env:PATH"
    $exe="$work/$Run/$Case-defaults.exe"
    $refs=@("$runtime/lib/mono/4.5/Facades/netstandard.dll","$json/Newtonsoft.Json.dll",
        "$assembly/Assembly-CSharp.dll","$assembly/Oathx.Sql.dll","$assembly/Oathx.Core.dll",
        "$assembly/Oathx.Entity.dll","$engine/UnityEngine.CoreModule.dll")|ForEach-Object {"/r:$_"}
    & "$runtime/bin/mono.exe" "$runtime/lib/mono/4.5/csc.exe" /nologo /optimize+ "/out:$exe" @refs "$PSScriptRoot/HistoryDefaults.cs"
    if($LASTEXITCODE){throw 'compile failed'}
    python -B "$PSScriptRoot/mono64.py" $runtime $exe 2>&1 | Tee-Object "$client/../outputs/save-db-20261222/$Run/$Case-defaults.log" | Select-Object -Last 5
    if($LASTEXITCODE){throw 'historical value comparison failed'}
} finally {
    $env:MONO_PATH, $env:PATH, $env:MINIWOW_SAVE_DIR = $old
}
