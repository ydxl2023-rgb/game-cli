param([Parameter(Mandatory=$true)][string]$round)
$ErrorActionPreference='Stop'
if ($round -notmatch '^R[123]$') { throw 'Expected R1, R2 or R3' }
$d=$PSScriptRoot
$u="client/Library/GameCLI/Continuous/DFIX-$round"
$oldPath = $env:MONO_PATH
Push-Location "$PSScriptRoot/../../.."
try {
$editor = 'D:/Program Files/Unity 2022.3.61f1/Editor/Data'
$mono = "$editor/MonoBleedingEdge"
$runtime = "$mono/bin/mono.exe"
$library=(Resolve-Path client/Library).Path
$assemblies = "$library/ScriptAssemblies"
$newtonsoft = "$library/PackageCache/com.unity.nuget.newtonsoft-json@3.2.1/Runtime/Newtonsoft.Json.dll"
$env:MONO_PATH = "$assemblies;$(Split-Path $newtonsoft);$editor/Managed/UnityEngine;$editor/Managed"
$work = "$library/GameCLI/DFIX"
$prior = "$library/GameCLI/Continuous/MW056-R3B/20261217-120105-602e7a8b/checkpoints/00054.json"
$route = (Get-ChildItem $u -Directory | Select-Object -First 1).FullName
& $runtime "$mono/lib/mono/4.5/mcs.exe" "-out:$work/ReviewConsumers.exe" "-r:$assemblies/Assembly-CSharp.dll" "-r:$assemblies/Oathx.Core.dll" "-r:$assemblies/Oathx.Widget.dll" "-r:$assemblies/Oathx.Entity.dll" "-r:$newtonsoft" "-r:$assemblies/Oathx.Expression.dll" "-r:$mono/lib/mono/4.5/Facades/netstandard.dll" "-r:$editor/Managed/UnityEngine/UnityEngine.CoreModule.dll" "$d/ReviewConsumers.cs"
if ($LASTEXITCODE -ne 0) { throw "Failed to compile" }
Set-Location client
& $runtime "$work/ReviewConsumers.exe" $prior $route | Tee-Object -FilePath "$work/review-consumers-$round.txt"
if ($LASTEXITCODE -ne 0) { throw "Failed to run" }
} finally {
    $env:MONO_PATH=$oldPath
    Pop-Location
}
