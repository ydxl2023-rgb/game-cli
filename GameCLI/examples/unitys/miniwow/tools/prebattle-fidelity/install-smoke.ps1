$ErrorActionPreference = 'Stop'
. "$PSScriptRoot/../hospital-ui/bridge.ps1"
Invoke-HospitalBridge @('asset','refresh') | Out-Null
Invoke-HospitalBridge @('compile','--wait') | Out-Null
$clip='Assets/Data/Scenes/Home/Opening/Recovered/Construction.anim'
$controller='Assets/Data/Scenes/Home/Opening/Recovered/Construction.controller'
$animation=@('animator','clip','import-json','--clip',$clip,'--json',"$PSScriptRoot/smoke-animation.json")
Invoke-HospitalBridge ($animation + @('--dry-run')) | Out-Null
Invoke-HospitalBridge $animation | Out-Null
Invoke-HospitalBridge @('animator','controller','create','--controller',$controller,'--dry-run') | Out-Null
Invoke-HospitalBridge @('animator','controller','create','--controller',$controller) | Out-Null
Invoke-HospitalBridge @('animator','state','add','--controller',$controller,'--state','Construction','--clip',$clip,'--dry-run') | Out-Null
Invoke-HospitalBridge @('animator','state','add','--controller',$controller,'--state','Construction','--clip',$clip) | Out-Null
$requested = [DateTime]::UtcNow
Set-Content "$PSScriptRoot/install.request" smoke
for ($index=0; $index -lt 120; $index++) {
    if ((Get-Item "$PSScriptRoot/install-result.json").LastWriteTimeUtc -ge $requested) { break }
    Start-Sleep -Milliseconds 500
}
if ($index -eq 120) { throw 'Operation binding timed out.' }
$result=Get-Content "$PSScriptRoot/install-result.json" -Raw | ConvertFrom-Json
if (!$result.ok) { throw $result.error }
