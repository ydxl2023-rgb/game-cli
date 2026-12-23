param([int]$After, [string]$Calibration, [string]$Town)
$ErrorActionPreference='Stop'
$d='D:/mwp123a'
$env:PYTHONPATH="D:/mwperf22/py;"+$PSScriptRoot
if(Get-Process -Id $After -ErrorAction Ignore){Wait-Process -Id $After}
if(!(Test-Path 'C:/MWP123a/heavy6/verified.json')){throw 'prior incomplete'}
python -X utf8 -B "$PSScriptRoot/long/record.py" $Calibration cross > "$d/$Calibration.out" 2> "$d/$Calibration.err"
if($LASTEXITCODE){throw 'inspect calibration'}
python -X utf8 -B "$PSScriptRoot/long/record.py" $Town town > "$d/$Town.out" 2> "$d/$Town.err"
if($LASTEXITCODE){throw 'inspect soak'}
python -X utf8 -B "$PSScriptRoot/trend.py" $Town > "$PSScriptRoot/long/$Town/trend.txt"
