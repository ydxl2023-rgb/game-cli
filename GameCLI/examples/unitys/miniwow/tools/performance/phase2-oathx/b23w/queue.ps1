param([string]$Tag,[Parameter(ValueFromRemainingArguments=$true)][string[]]$Jobs)
$ErrorActionPreference='Stop'
$d='D:/mwb23w'
$env:PYTHONPATH="D:/mwperf22/py;"+$PSScriptRoot
if((Test-Path "$d/$Tag.out") -or (Get-Process Audit -ErrorAction Ignore)){throw 'busy or used'}
Start-Process python -WindowStyle Hidden -WorkingDirectory (Get-Location).Path -ArgumentList (@('-X','utf8','-B',"$PSScriptRoot/run.py")+$Jobs) -PassThru -RedirectStandardOutput "$d/$Tag.out" -RedirectStandardError "$d/$Tag.err"
