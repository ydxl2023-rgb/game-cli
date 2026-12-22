param([string]$EditorData='D:/Program Files/Unity 2022.3.61f1/Editor/Data', [ValidatePattern('^[a-zA-Z0-9_-]+$')][string]$Variant='delivery')
$ErrorActionPreference='Stop'

$originalLocation = Get-Location
$originalEnvironment = @{}
foreach($key in "MINIWOW_SAVE_DIR","MONO_PATH","PATH","MW_LATE"){
    $originalEnvironment[$key] = [Environment]::GetEnvironmentVariable($key)
}
try {
    Set-Location "$PSScriptRoot/../../client"
    $assembly=(Resolve-Path "Library/MW-DB-20261222/$Variant").Path
    $json=(Resolve-Path Library/PackageCache/com.unity.nuget.newtonsoft-json@*/Runtime).Path
    $engine="$EditorData/Managed/UnityEngine"
    $runtime="$EditorData/MonoBleedingEdge"
    $env:MONO_PATH="$assembly;$json;$engine;$EditorData/Managed"
    $refs=@("$runtime/lib/mono/4.5/Facades/netstandard.dll","$json/Newtonsoft.Json.dll","$assembly/Assembly-CSharp.dll","$assembly/Oathx.Entity.dll","$engine/UnityEngine.CoreModule.dll")|ForEach-Object {"/r:$_"}
    & "$runtime/bin/mono.exe" "$runtime/lib/mono/4.5/csc.exe" /nologo "/out:$assembly/contracts.exe" @refs "$PSScriptRoot/Contracts.cs"
    if($LASTEXITCODE){throw 'compile failed'}
    python -B "$PSScriptRoot/../save-db/mono64.py" $runtime "$assembly/contracts.exe" > "$assembly/contracts.csv"
    if($LASTEXITCODE){throw 'contract enumeration failed'}
    Copy-Item "$assembly/contracts.csv" "$PSScriptRoot/contracts.csv"
} finally {
    foreach($key in $originalEnvironment.Keys){
        [Environment]::SetEnvironmentVariable($key, $originalEnvironment[$key])
    }
    Set-Location -LiteralPath $originalLocation.Path
}
