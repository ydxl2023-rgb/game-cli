param([string]$EditorData)
$ErrorActionPreference = 'Stop'
$priorMonoPath = $env:MONO_PATH
Push-Location "$PSScriptRoot/../../../client"
try {
    if (!$EditorData) {
        $editors = @(Get-Process Unity -ErrorAction SilentlyContinue | Select-Object -ExpandProperty Path -Unique)
        if ($editors.Count -ne 1) { throw 'Pass -EditorData pointing at the project Unity Editor/Data directory.' }
        $EditorData = Join-Path (Split-Path $editors[0]) Data
    }
    $mono = "$EditorData/MonoBleedingEdge"
    $work = New-Item -ItemType Directory -Force Library/GameCLI/EquipmentSystem/isolated
    $source = Join-Path $PSScriptRoot EquipmentCheck.cs
    $assemblies = "$PWD/Library/ScriptAssemblies"
    $json = @(Get-ChildItem "Library/PackageCache/com.unity.nuget.newtonsoft-json@*/Runtime/Newtonsoft.Json.dll")
    if ($json.Count -ne 1) { throw 'Expected one project Newtonsoft.Json runtime.' }
    $engine = "$EditorData/Managed/UnityEngine"
    $env:MONO_PATH = "$assemblies;$($json[0].DirectoryName);$engine;$EditorData/Managed;$mono/lib/mono/4.5/Facades"
    $references = @("$assemblies/Assembly-CSharp.dll", "$assemblies/Oathx.Entity.dll", "$assemblies/Oathx.Core.dll",
        "$assemblies/Oathx.Widget.dll", $json[0].FullName, "$engine/UnityEngine.CoreModule.dll",
        "$mono/lib/mono/4.5/Facades/netstandard.dll")
    $options = $references | ForEach-Object { "-r:$_" }
    & "$mono/bin/mono.exe" "$mono/lib/mono/4.5/mcs.exe" @options "-out:$work/EquipmentCheck.exe" $source
    if ($LASTEXITCODE -ne 0) { throw 'EquipmentCheck compilation failed.' }
    $files = @($source, $PSCommandPath, "$work/EquipmentCheck.exe") + $references +
        @(Get-ChildItem Assets/Data/Jsons/Excels -File -Filter '*.bytes' | Select-Object -ExpandProperty FullName)
    Get-FileHash -LiteralPath $files | Select-Object Path, Hash | ConvertTo-Json | Set-Content "$work/build.json"
    & "$mono/bin/mono.exe" "$work/EquipmentCheck.exe" 2>&1 | Tee-Object -FilePath "$work/result.log"
    if ($LASTEXITCODE -ne 0) { throw 'EquipmentCheck entity assertion failed.' }
} finally {
    Pop-Location
    $env:MONO_PATH = $priorMonoPath
}
