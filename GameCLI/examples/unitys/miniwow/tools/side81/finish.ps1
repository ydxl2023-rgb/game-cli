$ErrorActionPreference='Stop'
$c=(Resolve-Path client).Path
$r="$c/Library/GameCLI/Side81"
$cli="$c/Library/UnityCLI/UnityCLI.exe"
if(Test-Path "$c/Assets/Editor/SideBundleCheck.cs"){throw 'Pending probe cleanup'}
if((Get-CimInstance Win32_Process -Filter "name like 'ffmpeg%'") | Where-Object {$_.CommandLine -like '*Side81*'}){throw 'Recorder still running'}
& "$PSScriptRoot/switch.ps1" normal
for($i=0;$i -lt 90;$i++){
    $editor=Get-Process Unity
    if($editor.MainWindowTitle -like 'client - App - Android*'){
        $s=& $cli --project $c --format json run status | ConvertFrom-Json
        if($s.ok){break}
    }
    Start-Sleep 2
}
if(!$s.ok -or $s.data.isPlayingOrWillChangePlaymode -or $s.data.isPlaying){throw 'Normal Editor not idle'}
$s | ConvertTo-Json -Depth 8 | Set-Content "$r/stopped-end.json"
$editor | Select-Object Id,StartTime,MainWindowTitle | ConvertTo-Json | Set-Content "$r/normal-editor.json"
python -B tools/side81/profile.py verify
if($LASTEXITCODE){throw 'Business data verification failed'}
python -B tools/side81/restore.py
if($LASTEXITCODE){throw 'Readback required'}
python -B tools/side81/profile.py verify
if($LASTEXITCODE -or (Get-Content "$r/protected/verified.json" -Raw | ConvertFrom-Json).changed.Count){throw 'Namespace mismatch'}
