param([string]$Modes='release',[string]$Tag='build')
$ErrorActionPreference='Stop'
$d='D:/mwperf22'
$p="$d/client"
if((Get-Item $p).LinkType -or (Test-Path "$p/Temp/UnityLockfile") -or (Get-Content "$p/ProjectSettings/ProjectSettings.asset" -Raw) -notmatch 'companyName: MWPerfIsolated22'){throw 'invalid copy'}
New-Item -Type Directory "$d/tools/android-build","$d/$Tag" -Force|Out-Null
Copy-Item "$PSScriptRoot/AuditBuild.cs" "$p/Assets/Editor/"
Copy-Item "$PSScriptRoot/AuditProbe.cs" "$p/Assets/Scripts/"
$file="$p/Assets/Scripts/Systems/Home/Storage/MiniwowStore.cs"
$source=Get-Content $file -Raw
$source.Replace("#if UNITY_EDITOR`n    private static readonly string sandbox", "#if UNITY_EDITOR || UNITY_STANDALONE_WIN`n    private static readonly string sandbox").Replace("#if UNITY_EDITOR`r`n    private static readonly string sandbox","#if UNITY_EDITOR || UNITY_STANDALONE_WIN`r`n    private static readonly string sandbox").Replace('string root = Application.persistentDataPath;', 'string root = sandbox ?? throw new InvalidOperationException("Missing sandbox");') |Set-Content $file -NoNewline
if((Get-Content $file -Raw) -notmatch 'UNITY_STANDALONE_WIN'){throw 'sandbox'}
$env:MINIWOW_SAVE_DIR="$d/$Tag"
$env:AUDIT_BUILDS=$Modes
Start-Process 'D:/Program Files/Unity 2022.3.61f1/Editor/Unity.exe' -WindowStyle Hidden -PassThru -WorkingDirectory $p -ArgumentList "-batchmode -quit -projectPath $p -buildTarget Win64 -executeMethod AuditBuild.Build -logFile $d/$Tag/log.txt"
