$ErrorActionPreference = 'Stop'
. "$PSScriptRoot/../hospital-ui/bridge.ps1"
python "$PSScriptRoot/taskbar.py"
if ($LASTEXITCODE -ne 0) { throw 'TaskCom input generation failed.' }
Invoke-HospitalBridge @('asset', 'refresh') | Out-Null
Invoke-HospitalBridge @('compile', '--wait') | Out-Null
$errors = Invoke-HospitalBridge @('console', '--type', 'error', '--count', '10')
if ($errors.data.totalCount -ne 0) { throw 'Resolve Unity errors before authoring TaskCom.' }
$arguments = @('ugui', 'UIHomeTaskBar', '--json', "$PSScriptRoot/taskbar-ui.json",
    '--manifest', "$PSScriptRoot/taskbar-materials.json", '--prefab',
    'Assets/Data/Widgets/Home/TaskBar/UIHomeTaskBar.prefab', '--no-scene-replace')
Invoke-HospitalBridge ($arguments + @('--dry-run')) | Out-Null
Invoke-HospitalBridge $arguments | Out-Null
$requested = Get-Date
Set-Content "$PSScriptRoot/taskbar.request" 'install'
for ($attempt = 0; $attempt -lt 60; $attempt++) {
    $result = Get-Item "$PSScriptRoot/install-result.json" -ErrorAction SilentlyContinue
    if ($result -and $result.LastWriteTime -ge $requested) { break }
    Start-Sleep -Milliseconds 500
}
if (!$result -or $result.LastWriteTime -lt $requested) { throw 'TaskCom installation timed out.' }
$installed = Get-Content $result.FullName -Raw | ConvertFrom-Json
if (!$installed.ok) { throw $installed.error }
$metadata = @('widget-metadata', 'UIHome', '--vm', 'VMHome', '--prefab',
    'Assets/Data/Widgets/Home/UIHome.prefab')
Invoke-HospitalBridge ($metadata + @('--dry-run')) | Out-Null
Invoke-HospitalBridge $metadata | Out-Null
$errors = Invoke-HospitalBridge @('console', '--type', 'error', '--count', '10')
if ($errors.data.totalCount -ne 0) { throw 'TaskCom authoring reported Unity errors.' }
