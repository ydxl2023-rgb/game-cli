$ErrorActionPreference = 'Stop'
. "$PSScriptRoot/../../hospital-ui/bridge.ps1"
$hospitalEvidence = "$PSScriptRoot/native.jsonl"
python -B "$PSScriptRoot/build_drag.py"
if ($LASTEXITCODE -ne 0) { throw 'Drag transition sampling failed.' }
$clip = 'Assets/Data/Widgets/Opening/GuideDrag.anim'
$controller = 'Assets/Data/Widgets/Opening/GuideDrag.controller'
$command = @('animator','clip','import-json','--clip',$clip,'--json',"$PSScriptRoot/drag-animation.json")
Invoke-HospitalBridge ($command + @('--dry-run')) | Out-Null
Invoke-HospitalBridge $command | Out-Null
if (!(Test-Path "$hospitalProject/$controller")) {
    $command = @('animator','controller','create','--controller',$controller)
    Invoke-HospitalBridge ($command + @('--dry-run')) | Out-Null
    Invoke-HospitalBridge $command | Out-Null
}
if (!(Select-String -Path "$hospitalProject/$controller" -Pattern '^\s*m_Name: Drag$' -Quiet)) {
    $command = @('animator','state','add','--controller',$controller,'--state','Drag','--clip',$clip)
    Invoke-HospitalBridge ($command + @('--dry-run')) | Out-Null
    Invoke-HospitalBridge $command | Out-Null
}
$request = "$hospitalProject/Library/GameCLI/MW054/opening.request"
if (Test-Path $request) { throw 'Opening installation already requested' }
Set-Content "$request.result" 'pending'
Set-Content $request 'install'
$deadline = (Get-Date).AddSeconds(45)
do {
    Start-Sleep -Milliseconds 500
    $result = Get-Content "$request.result" -Raw
} while ($result.Trim() -eq 'pending' -and (Get-Date) -lt $deadline)
if ($result -ne 'installed') { throw $result }
$result
