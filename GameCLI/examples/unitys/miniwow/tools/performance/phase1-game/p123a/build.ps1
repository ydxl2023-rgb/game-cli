param([string]$Stage)
$ErrorActionPreference='Stop'
$d='D:/mwp123a'
$p="$d/client"
if($Stage -notmatch '^(original|A[1-6])\w*$' -or (Test-Path "$d/$Stage") -or (Get-Item $p).LinkType -or (Test-Path "$p/Temp/UnityLockfile") -or (Get-Content "$p/ProjectSettings/ProjectSettings.asset" -Raw) -notmatch 'companyName: MWPhase123a'){throw 'invalid copy'}
New-Item -ItemType Directory "$d/$Stage","$d/$Stage/sandbox" | Out-Null
Copy-Item "$PSScriptRoot/AuditBuild.cs" "$p/Assets/Editor/"
Copy-Item "$PSScriptRoot/AuditProbe.cs" "$p/Assets/Scripts/"
$env:MINIWOW_SAVE_DIR="$d/$Stage/sandbox"
$env:AUDIT_BUILDS=$Stage
Start-Process 'D:/Program Files/Unity 2022.3.61f1/Editor/Unity.exe' -WindowStyle Hidden -PassThru -WorkingDirectory $p -ArgumentList "-batchmode -quit -projectPath $p -buildTarget Win64 -executeMethod AuditBuild.Build -logFile $d/$Stage/log.txt"
