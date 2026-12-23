$ErrorActionPreference='Stop'
python -B "$PSScriptRoot/clone.py"
if($LASTEXITCODE){throw "snapshot differs"}
& "$PSScriptRoot/build.ps1" A1
