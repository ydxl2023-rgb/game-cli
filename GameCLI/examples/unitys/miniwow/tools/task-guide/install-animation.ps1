$ErrorActionPreference = 'Stop'
. "$PSScriptRoot/../hospital-ui/bridge.ps1"
$prefab = 'Assets/Data/Widgets/Task/UITaskGuideFinger.prefab'
$clip = 'Assets/Data/Widgets/Task/GuideClick.anim'
$controller = 'Assets/Data/Widgets/Task/GuideClick.controller'
$ui = @('ugui','UITaskGuideFinger','--json',"$PSScriptRoot/finger-animated.json",
    '--manifest',"$PSScriptRoot/finger-animated.materials.json",'--prefab',$prefab,'--no-scene-replace')
Invoke-HospitalBridge ($ui + @('--dry-run')) | Out-Null
Invoke-HospitalBridge $ui | Out-Null
$animation = @('animator','clip','import-json','--clip',$clip,'--json',"$PSScriptRoot/click-animation.json")
Invoke-HospitalBridge ($animation + @('--dry-run')) | Out-Null
Invoke-HospitalBridge $animation | Out-Null
Invoke-HospitalBridge @('animator','controller','create','--controller',$controller,'--dry-run') | Out-Null
Invoke-HospitalBridge @('animator','controller','create','--controller',$controller) | Out-Null
Invoke-HospitalBridge @('animator','state','add','--controller',$controller,'--state','Click','--clip',$clip,'--dry-run') | Out-Null
Invoke-HospitalBridge @('animator','state','add','--controller',$controller,'--state','Click','--clip',$clip) | Out-Null
$requestedAt = [DateTime]::UtcNow
Set-Content "$PSScriptRoot/bind.request" animation
for ($index=0; $index -lt 120; $index++) {
    if ((Test-Path "$PSScriptRoot/bind-result.json") -and
        (Get-Item "$PSScriptRoot/bind-result.json").LastWriteTimeUtc -ge $requestedAt) { break }
    Start-Sleep -Milliseconds 500
}
if ($index -eq 120) { throw 'Guide animation binding timed out.' }
$result = Get-Content "$PSScriptRoot/bind-result.json" -Raw | ConvertFrom-Json
if (!$result.ok) { throw 'Guide animation binding failed.' }
Invoke-HospitalBridge @('animator','inspect','--clip',$clip) | ConvertTo-Json -Depth 20 |
    Set-Content "$PSScriptRoot/animation-install-result.json"
