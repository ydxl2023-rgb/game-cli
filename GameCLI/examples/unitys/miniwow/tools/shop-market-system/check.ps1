$ErrorActionPreference = 'Stop'
Set-Location "$PSScriptRoot/../../client"
$editors = @(Get-Process Unity | Select-Object -ExpandProperty Path -Unique)
if ($editors.Count -ne 1) { throw 'Expected one Unity installation in use.' }
$data = Join-Path (Split-Path $editors[0]) Data
$rsp = Get-ChildItem Library/Bee/artifacts/*E.dag/Assembly-CSharp.rsp | Sort-Object LastWriteTime -Descending | Select-Object -First 1
$work = New-Item -ItemType Directory -Force Library/MW075
$options = Get-Content $rsp | Where-Object { $_ -notmatch '^-(refout|out|target):' }
$options + '-target:exe','-main:TradeCheck','-out:Library/MW075/TradeCheck.exe','"../tools/shop-market-system/TradeCheck.cs"' | Set-Content "$work/check.rsp" -Encoding utf8
& "$data/NetCoreRuntime/dotnet.exe" "$data/DotNetSdkRoslyn/csc.dll" -noconfig -nostdlib '@Library/MW075/check.rsp'
if ($LASTEXITCODE) { throw 'Compile failed' }
$json = $options | Where-Object { $_ -match '/Newtonsoft.Json.dll"$' } | Select-Object -First 1
if (!$json) { throw 'Newtonsoft.Json reference unavailable.' }
$jsonDirectory = Split-Path (Resolve-Path $json.Split('"')[1])
$env:MONO_PATH = "$PWD/Library/ScriptAssemblies;$jsonDirectory;$data/Managed/UnityEngine;$data/Managed"
& "$data/MonoBleedingEdge/bin/mono.exe" "$work/TradeCheck.exe"
if ($LASTEXITCODE) { throw 'Isolated check failed' }
