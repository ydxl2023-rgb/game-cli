$ErrorActionPreference = 'Stop'
. "$PSScriptRoot/../hospital-ui/bridge.ps1"
$prefab = 'Assets/Data/Widgets/Home/UIHomeSettlement.prefab'
Invoke-HospitalBridge @('ugui','UIHomeSettlement','--json',"$PSScriptRoot/UIHomeSettlement.json",
    '--manifest',"$PSScriptRoot/UIHomeSettlement.materials.json",'--prefab',$prefab,
    '--dry-run','--no-scene-replace') | Out-Null
Invoke-HospitalBridge @('ugui','UIHomeSettlement','--json',"$PSScriptRoot/UIHomeSettlement.json",
    '--manifest',"$PSScriptRoot/UIHomeSettlement.materials.json",'--prefab',$prefab,
    '--no-scene-replace') | Out-Null
Invoke-HospitalBridge @('components','add','--asset',$prefab,'--path','UIHomeSettlement',
    '--component','UIHomeSettlement') | Out-Null
$requestedAt = [DateTime]::UtcNow
Set-Content "$PSScriptRoot/settlement-bind.request" install
for ($index = 0; $index -lt 120; $index++) {
    if ((Test-Path "$PSScriptRoot/settlement-bind-result.json") -and
        (Get-Item "$PSScriptRoot/settlement-bind-result.json").LastWriteTimeUtc -ge $requestedAt) { break }
    Start-Sleep -Milliseconds 500
}
if ($index -eq 120) { throw 'Settlement binding timed out.' }
$binding = Get-Content "$PSScriptRoot/settlement-bind-result.json" -Raw | ConvertFrom-Json
if (!$binding.ok) { throw $binding.error }
Invoke-HospitalBridge @('widget-metadata','UIHomeSettlement','--vm','VMHomeSettlement',
    '--prefab',$prefab,'--dry-run') | Out-Null
Invoke-HospitalBridge @('widget-metadata','UIHomeSettlement','--vm','VMHomeSettlement',
    '--prefab',$prefab) | Out-Null
