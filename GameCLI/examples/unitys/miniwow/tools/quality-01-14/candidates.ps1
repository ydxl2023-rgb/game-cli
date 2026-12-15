param([string]$Label='qa3')
$ErrorActionPreference='Stop'
Set-Location "$PSScriptRoot/../../client"
$editor=& Library/UnityCLI/UnityCLI.exe --project (Get-Location).Path --format json run status|ConvertFrom-Json
if(!$editor.ok -or $editor.data.isPlayingOrWillChangePlaymode -or $editor.data.isPaused -or (Test-Path Library/MW024-player-backup.json)){throw 'Editor not idle'}
$path='Library/GameCLI/HeroSystem/completion/recruit-candidate'

foreach($step in 'preview','apply','verify'){
    if(Test-Path "$path.request"){throw 'Pending request'}
    $start=[datetime]::UtcNow
    $step|Set-Content "$path.tmp"
    Move-Item -LiteralPath "$path.tmp" -Destination "$path.request"
    do{
        Start-Sleep -Milliseconds 300
        if(([datetime]::UtcNow-$start).TotalSeconds -gt 120){throw 'timeout'}
        $item=Get-Item "$path.response" -ErrorAction SilentlyContinue
    }until($item -and $item.LastWriteTimeUtc -ge $start)
    $out="Library/GameCLI/Quality/candidate-$Label-$step.json"
    Copy-Item "$path.response" $out
    $data=Get-Content $out -Raw|ConvertFrom-Json
    "$step ok=$($data.ok) matched=$($data.matched)"
    if(!$data.ok -or ($step -ne 'preview' -and !$data.matched)){throw $step}
}


