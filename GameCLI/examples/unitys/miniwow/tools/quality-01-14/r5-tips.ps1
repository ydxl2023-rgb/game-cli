param([string]$Label='qa5')
$ErrorActionPreference='Stop'
Set-Location "$PSScriptRoot/../../client"
$editor=& Library/UnityCLI/UnityCLI.exe --project (Get-Location).Path --format json run status|ConvertFrom-Json
if(!$editor.ok -or $editor.data.isPlayingOrWillChangePlaymode -or $editor.data.isPaused -or (Test-Path Library/MW024-player-backup.json)){throw 'Editor not idle'}
$path='Library/GameCLI/Quality/forge-tip'

foreach($step in 'preview','apply','verify'){
    if(Test-Path "$path-request.txt"){throw 'Pending request'}
    $start=[datetime]::UtcNow
    $step|Set-Content "$path.tmp"
    Move-Item -LiteralPath "$path.tmp" -Destination "$path-request.txt"
    do{
        Start-Sleep -Milliseconds 300
        if(([datetime]::UtcNow-$start).TotalSeconds -gt 120){throw 'timeout'}
        $item=Get-Item "$path-result.json" -ErrorAction SilentlyContinue
    }until($item -and $item.LastWriteTimeUtc -ge $start)
    $out="Library/GameCLI/Quality/forge-tip-$Label-$step.json"
    Copy-Item "$path-result.json" $out
    $data=Get-Content $out -Raw|ConvertFrom-Json
    "$step ok=$($data.ok) before=$($data.before) after=$($data.after)"
    if(!$data.ok -or ($step -ne 'preview' -and $data.after -ne 0)){throw $step}
}




