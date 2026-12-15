param([string]$Label='qa5')
$ErrorActionPreference='Stop'
Set-Location "$PSScriptRoot/../../client"
$editor=& Library/UnityCLI/UnityCLI.exe --project (Get-Location).Path --format json run status|ConvertFrom-Json
if(!$editor.ok -or $editor.data.isPlayingOrWillChangePlaymode -or $editor.data.isPaused -or (Test-Path Library/MW024-player-backup.json)){throw 'Editor not idle'}
$path='Library/GameCLI/HeroSystem/page'

foreach($step in 'preview','apply','verify'){
    if(Test-Path "$path.request"){throw 'Pending request'}
    $start=[datetime]::UtcNow
    "title-$step"|Set-Content "$path.tmp"
    Move-Item -LiteralPath "$path.tmp" -Destination "$path.request"
    do{
        Start-Sleep -Milliseconds 300
        if(([datetime]::UtcNow-$start).TotalSeconds -gt 120){throw 'timeout'}
        $item=Get-Item "$path.response" -ErrorAction SilentlyContinue
    }until($item -and $item.LastWriteTimeUtc -ge $start)
    $out="Library/GameCLI/Quality/title-$Label-$step.json"
    Copy-Item "$path.response" $out
    $data=Get-Content $out -Raw|ConvertFrom-Json
    "$step ok=$($data.ok) "
    if(!$data.ok){throw $step}
}



