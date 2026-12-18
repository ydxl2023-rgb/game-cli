$w='client/Library/GameCLI/Fixed174'
$w=(Resolve-Path $w/review).Path
$editor = 'D:/Program Files/Unity 2022.3.61f1/Editor/Data'
$mono = "$editor/MonoBleedingEdge"
$runtime = "$mono/bin/mono.exe"
$library=(Resolve-Path client/Library).Path
$assemblies = "$library/ScriptAssemblies"
$newtonsoft = "$library/PackageCache/com.unity.nuget.newtonsoft-json@3.2.1/Runtime/Newtonsoft.Json.dll"
$env:MONO_PATH = "$assemblies;$(Split-Path $newtonsoft);$editor/Managed/UnityEngine;$editor/Managed"
$inputFile="$library/GameCLI/Continuous/DFIX-R3/20261218-023713-fe99c62d/checkpoints/00010.json"
$sha='d3c913347460b10c1c33f401f21733a595a1bfd2a536ee48b44ce4a54c52eadd'
& $runtime "$mono/lib/mono/4.5/mcs.exe" "-out:$w/FixedReportReview.exe" "-r:$assemblies/Assembly-CSharp.dll" "-r:$assemblies/Oathx.Core.dll" "-r:$assemblies/Oathx.Widget.dll" "-r:$assemblies/Oathx.Entity.dll" "-r:$newtonsoft" "-r:$assemblies/Oathx.Expression.dll" "-r:$mono/lib/mono/4.5/Facades/netstandard.dll" "-r:$editor/Managed/UnityEngine/UnityEngine.CoreModule.dll" "$w/FixedReportReview.cs"
if ($LASTEXITCODE -ne 0) { throw "Failed to compile" }
Set-Location client
& $runtime "$w/FixedReportReview.exe" $inputFile $sha ../research/config-study/tables/tbbattlearea.json > "$w/logic.jsonl" 2> "$w/logic.err"
$LASTEXITCODE
Get-Content "$w/logic.err" -Tail 4
Get-Content "$w/logic.jsonl" -First 1 | ForEach-Object {$_.Substring(0,[Math]::Min($_.Length,420))}

