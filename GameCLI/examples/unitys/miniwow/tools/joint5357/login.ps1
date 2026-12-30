param([ValidateSet('partial','legacy','main','forge','shade','guided','final')][string]$Mode)
$ErrorActionPreference='Stop'
$client=(Resolve-Path client).Path
$out="$client/Library/GameCLI/Joint5357/$Mode-$(Get-Date -Format HHmmssfff)"
$cli="$client/Library/UnityCLI/UnityCLI.exe"
for($i=0;$i -lt 45;$i++){
  $editor=Get-Process Unity
  if($editor.MainWindowTitle -like 'client - App - Android*'){
    $s=& $cli --project $client --format json run status | ConvertFrom-Json
    if($s.ok){break}
  }
  Start-Sleep 2
}
if(!$s.ok -or $s.data.isPlayingOrWillChangePlaymode){throw 'Editor not idle'}
$s |ConvertTo-Json -Depth 8 |Set-Content "$out-idle.json"
Get-Process Unity|Select-Object Id,StartTime,MainWindowTitle|ConvertTo-Json|Set-Content "$out-process.json"
& $cli --project $client --format json run play |Set-Content "$out-play.json"
if($LASTEXITCODE){throw 'play failed'}
Start-Sleep 10
python -B tools/joint5357/login.py $Mode


