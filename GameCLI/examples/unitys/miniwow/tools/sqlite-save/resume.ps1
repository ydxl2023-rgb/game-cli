param([string]$Source='D:/MWBuild-20261222/after-20261222-172416/miniwow.db')
$ErrorActionPreference='Stop'

$originalLocation = Get-Location
$originalEnvironment = @{}
foreach($key in "MINIWOW_SAVE_DIR","MONO_PATH","PATH","MW_LATE"){
    $originalEnvironment[$key] = [Environment]::GetEnvironmentVariable($key)
}
try {
    $root='D:/MWBuild-20261222'
    $copy="$root/client"
    if((Get-Content "$copy/ProjectSettings/ProjectSettings.asset" -Raw) -notmatch 'companyName: MWStorageIsolated' -or
        (Test-Path "$copy/Temp/UnityLockfile") -or !(Test-Path "$copy/Assets/Scripts/Systems/Home/Storage/MiniwowStore.cs")){throw 'Require idle isolated candidate'}
    $run="$root/resume-$(Get-Date -Format 'yyyyMMdd-HHmmss')"
    New-Item -ItemType Directory $run|Out-Null
    $tool="$PSScriptRoot/../save-db/save_db.py"
    python -B $tool backup $Source "$run/a" "$run/b" > "$run/backup.json"
    if($LASTEXITCODE){throw 'backup'}
    $sha=(Get-Content "$run/backup.json" -Raw|ConvertFrom-Json).sha256
    python -B $tool restore "$run/a/miniwow.db" "$run/b/miniwow.db" $sha "$run/play" > "$run/restore.json"
    if($LASTEXITCODE){throw 'restore'}
    $env:MINIWOW_SAVE_DIR="$run/play"
    $unity='D:/Program Files/Unity 2022.3.61f1/Editor/Unity.exe'
    Set-Location $copy
    python -X utf8 -B "$PSScriptRoot/../performance/instrument.py" add
    if($LASTEXITCODE){throw 'instrumentation'}
    Copy-Item "$PSScriptRoot/TowerResume.cs" Assets/Editor
    Write-Output $run
    $process=Start-Process -WindowStyle Hidden -PassThru $unity -WorkingDirectory $copy -ArgumentList "-projectPath $copy -buildTarget Android -executeMethod TowerResume.Begin -logFile $run/editor.log"
    if(!$process.WaitForExit(240000)){throw "Timeout. Inspect $run/editor.log, pid $($process.Id)"}
    Get-Content "$run/editor.log"|Select-String 'MW_|error CS|Exception:'|Select-Object -Last 30
    python -X utf8 -B "$PSScriptRoot/../performance/instrument.py" remove
    if($LASTEXITCODE){throw 'probe changed'}
    Move-Item -LiteralPath 'D:/MWBuild-20261222/client/Assets/Editor/TowerResume.cs' -Destination $run
    if($process.ExitCode -ne 0 -or !(Test-Path 'Library/MWPerf/resume.json')){throw "Editor failed $run"}
    Copy-Item Library/MWPerf/resume.json $run
} finally {
    foreach($key in $originalEnvironment.Keys){
        [Environment]::SetEnvironmentVariable($key, $originalEnvironment[$key])
    }
    Set-Location -LiteralPath $originalLocation.Path
}
