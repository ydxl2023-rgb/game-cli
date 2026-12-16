param([string]$editor = 'D:/Program Files/Unity 2022.3.61f1/Editor/Data', [string[]]$snapshots = @())
$ErrorActionPreference = 'Stop'
$product = (Resolve-Path "$PSScriptRoot/../../..").Path
$library = "$product/client/Library"
$work = "$library/GameCLI/StatueSystem/chapter-recovery"
New-Item -ItemType Directory -Path $work -Force | Out-Null
$assemblies = "$library/ScriptAssemblies"
$mono = "$editor/MonoBleedingEdge"
$runtime = "$mono/bin/mono.exe"
$newtonsoft = (Get-Item "$library/PackageCache/com.unity.nuget.newtonsoft-json@3.2.1/Runtime/Newtonsoft.Json.dll").FullName
$cecil = "$mono/lib/mono/gac/Mono.Cecil/0.11.1.0__0738eb9f132ed756/Mono.Cecil.dll"
$originalPath = $env:MONO_PATH
Push-Location $work
try {
    $env:MONO_PATH = "$assemblies;$(Split-Path $newtonsoft);$editor/Managed/UnityEngine;$editor/Managed"
    & $runtime "$mono/lib/mono/4.5/mcs.exe" "-out:$work/Check.exe" "-r:$assemblies/Assembly-CSharp.dll" "-r:$assemblies/Oathx.Core.dll" "-r:$assemblies/Oathx.Widget.dll" "-r:$assemblies/Oathx.Entity.dll" "-r:$newtonsoft" "-r:$cecil" "-r:$assemblies/Oathx.Expression.dll" "-r:$mono/lib/mono/4.5/Facades/netstandard.dll" "-r:$editor/Managed/UnityEngine/UnityEngine.CoreModule.dll" "$PSScriptRoot/ChapterRecovery.cs"
    if ($LASTEXITCODE -ne 0) { throw "Compilation failed ($LASTEXITCODE)" }
    & $runtime "$work/Check.exe" $product @snapshots | Tee-Object "$work/result.txt"
    if ($LASTEXITCODE -ne 0) { throw "Offline checks failed ($LASTEXITCODE)" }
} finally {
    Pop-Location
    $env:MONO_PATH = $originalPath
}

