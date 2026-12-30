param([Parameter(Mandatory)][string]$AssemblyPath, [string]$EditorData="D:/Program Files/Unity 2022.3.61f1/Editor/Data")
$ErrorActionPreference = "Stop"
$assembly = (Resolve-Path -LiteralPath $AssemblyPath).Path
$client = (Resolve-Path "$PSScriptRoot/../../../client").Path
$runtime = "$EditorData/MonoBleedingEdge"
$engine = "$EditorData/Managed/UnityEngine"
$json = (Resolve-Path "$client/Library/PackageCache/com.unity.nuget.newtonsoft-json@*/Runtime").Path
$old = @($env:MINIWOW_SAVE_DIR, $env:MONO_PATH, $env:PATH)
try {
    $env:MINIWOW_SAVE_DIR = "$assembly/unused-attribute-sandbox"
    $env:MONO_PATH = "$assembly;$json;$engine;$EditorData/Managed"
    $env:PATH = "$assembly;$env:PATH"
    $refs = @("$runtime/lib/mono/4.5/Facades/netstandard.dll", "$json/Newtonsoft.Json.dll",
        "$assembly/Assembly-CSharp.dll", "$assembly/Oathx.Core.dll", "$assembly/Oathx.Entity.dll",
        "$engine/UnityEngine.CoreModule.dll") | ForEach-Object {"/r:$_"}
    $exe = "$assembly/relic-attributes.exe"
    & "$runtime/bin/mono.exe" "$runtime/lib/mono/4.5/csc.exe" /nologo /optimize+ "/out:$exe" @refs "$PSScriptRoot/RelicAttributeChecks.cs"
    if ($LASTEXITCODE) { throw "Probe compilation failed" }
    python -B "$PSScriptRoot/../../save-db/mono64.py" $runtime $exe "$client/Assets/Data/Jsons/Excels"
    if ($LASTEXITCODE) { throw "Attribute checks failed" }
} finally {
    $env:MINIWOW_SAVE_DIR, $env:MONO_PATH, $env:PATH = $old
}
