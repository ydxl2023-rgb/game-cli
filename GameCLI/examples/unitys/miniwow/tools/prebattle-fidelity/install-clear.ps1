$ErrorActionPreference = 'Stop'
. "$PSScriptRoot/../hospital-ui/bridge.ps1"
Invoke-HospitalBridge @('asset','refresh') | Out-Null
Invoke-HospitalBridge @('compile','--wait') | Out-Null
$clip='Assets/Data/Widgets/Opening/Opening/GuideArrow.anim'
$controller='Assets/Data/Widgets/Opening/Opening/GuideArrow.controller'
$animation=@('animator','clip','import-json','--clip',$clip,'--json',"$PSScriptRoot/arrow-animation.json")
Invoke-HospitalBridge ($animation + @('--dry-run')) | Out-Null
Invoke-HospitalBridge $animation | Out-Null
Invoke-HospitalBridge @('animator','controller','create','--controller',$controller,'--dry-run') | Out-Null
Invoke-HospitalBridge @('animator','controller','create','--controller',$controller) | Out-Null
Invoke-HospitalBridge @('animator','state','add','--controller',$controller,'--state','Arrow','--clip',$clip,'--dry-run') | Out-Null
Invoke-HospitalBridge @('animator','state','add','--controller',$controller,'--state','Arrow','--clip',$clip) | Out-Null
$prefab = 'Assets/Data/Widgets/Opening/Opening/UIClearOperation.prefab'
$layoutArguments = @('ugui','UIClearOperation','--json',"$PSScriptRoot/clear-ui.json",
    '--manifest',"$PSScriptRoot/clear-materials.json",'--prefab',$prefab,'--no-scene-replace')
Invoke-HospitalBridge ($layoutArguments + @('--dry-run')) | Out-Null
Invoke-HospitalBridge $layoutArguments | Out-Null
$requested = [DateTime]::UtcNow
Set-Content "$PSScriptRoot/install.request" clear
for ($index=0; $index -lt 120; $index++) {
    if ((Get-Item "$PSScriptRoot/install-result.json").LastWriteTimeUtc -ge $requested) { break }
    Start-Sleep -Milliseconds 500
}
if ($index -eq 120) { throw 'Operation binding timed out.' }
$result=Get-Content "$PSScriptRoot/install-result.json" -Raw | ConvertFrom-Json
if (!$result.ok) { throw $result.error }
$metadata = @('widget-metadata','UIHomeOpening','--vm','VMHomeOpening',
    '--prefab','Assets/Data/Widgets/Opening/UIHomeOpening.prefab')
Invoke-HospitalBridge ($metadata + @('--dry-run')) | Out-Null
Invoke-HospitalBridge $metadata | Out-Null
